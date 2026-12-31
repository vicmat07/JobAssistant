using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.JobApplications;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Features.JobApplications.Writing;

/// <summary>
/// Writes the resume and cover letter and has every statement fact-checked. Names, employers, titles, dates,
/// education and languages are copied from the profile, so the model only influences wording and emphasis.
/// </summary>
internal class ApplicationWriter(
    IAgent<WriterInput, WriterOutput> writer,
    IAgent<ReviewInput, ReviewOutput> reviewer,
    ILogger<ApplicationWriter> logger)
{
    private const int MaxAttempts = 2;

    public async Task<ApplicationDraft> WriteAsync(
        JobInformation job, FitReport report, CandidateProfileDto profile, CancellationToken cancellationToken)
    {
        using var workflow = Telemetry.StartWorkflow("application_writing");
        var facts = new ProfileFacts(profile, DateOnly.FromDateTime(DateTime.UtcNow));
        var positions = profile.ExperienceItems
            .Select((x, index) => new WriterPosition(index, x.Title, x.Employer, x.Description, x.Technologies))
            .ToList();
        var requirements = report.Requirements
            .Select(x => new WriterRequirement(x.Requirement, x.Verdict))
            .ToList();

        var knownSkills = profile.Skills.Select(x => x.Name)
            .Concat(profile.ExperienceItems.SelectMany(x => x.Technologies))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x, StringComparer.OrdinalIgnoreCase);

        IReadOnlyList<string> corrections = [];
        for (var attempt = 1; ; attempt++)
        {
            var written = await writer.ExecuteAsync(
                new WriterInput(job.Title, job.Company, requirements, facts.All, positions, [.. knownSkills.Keys], corrections), cancellationToken);
            if (string.IsNullOrWhiteSpace(written.CoverLetterOpening) || written.CoverLetterBody.All(string.IsNullOrWhiteSpace))
                throw new LlmException("The writer agent returned an incomplete cover letter.");

            var statements = GetStatements(written);
            var review = await reviewer.ExecuteAsync(
                new ReviewInput(job.Title, job.Company, facts.All, [.. statements.Select(x => new ReviewStatement(x.Id, x.Text))]),
                cancellationToken);
            var checks = statements.ToDictionary(x => x.Id, x => Check(x, review, facts));
            logger.LogEvaluation(
                "fact_check", checks.Values.Count(x => x.IsSupported), checks.Count,
                $"statements are supported by the profile in attempt {attempt}");

            if (checks.Values.All(x => x.IsSupported) || attempt == MaxAttempts)
                return BuildDraft(written, statements, checks, knownSkills, job, profile);

            corrections = [.. checks.Values.SelectMany(x => x.Issues)];
        }
    }

    private static List<Statement> GetStatements(WriterOutput written)
    {
        IEnumerable<(StatementKind Kind, int Position, string Text)> texts =
        [
            (StatementKind.Headline, 0, written.ResumeHeadline),
            (StatementKind.Summary, 0, written.ProfessionalSummary),
            .. written.Experience.SelectMany(x => x.Bullets.Select(bullet => (StatementKind.Bullet, x.PositionIndex, bullet))),
            (StatementKind.LetterOpening, 0, written.CoverLetterOpening),
            .. written.CoverLetterBody.Select(x => (StatementKind.LetterBody, 0, x)),
            (StatementKind.LetterClosing, 0, written.CoverLetterClosing)
        ];
        return
        [
            .. texts
                .Where(x => !string.IsNullOrWhiteSpace(x.Text))
                .Select((x, index) => new Statement(index + 1, x.Kind, x.Position, x.Text.Trim()))
        ];
    }

    private static StatementCheck Check(Statement statement, ReviewOutput review, ProfileFacts facts)
    {
        if (review.Results.FirstOrDefault(x => x.StatementId == statement.Id) is not { } result)
            return new StatementCheck(statement, "", ["The fact check skipped: " + statement.Text]);

        // The model's verdict is not trusted on its own: a supported claim has to cite at least one existing fact.
        var claims = result.Claims
            .Where(x => x.Kind == ClaimKind.Background)
            .Select(x => (x.Claim, x.Supported, Evidence: facts.Resolve(x.FactIds))).ToList();
        return new StatementCheck(
            statement,
            string.Join("; ", claims.SelectMany(x => x.Evidence).Select(x => x.Text).Distinct()),
            [
                .. claims
                    .Where(x => !x.Supported || x.Evidence.Count == 0)
                    .Select(x => $"\"{x.Claim}\" is not supported by the profile. It was used in: {statement.Text}")
            ]);
    }

    private static ApplicationDraft BuildDraft(
        WriterOutput written,
        List<Statement> statements,
        Dictionary<int, StatementCheck> checks,
        Dictionary<string, string> knownSkills,
        JobInformation job,
        CandidateProfileDto profile)
    {
        // The resume can fall back on the profile's own words, so nothing unsupported ends up in it.
        // A letter cannot: unsupported paragraphs stay in, and the draft is flagged for a person to review.
        var kept = statements
            .Where(x => checks[x.Id].IsSupported
                        || x.Kind is StatementKind.LetterOpening or StatementKind.LetterBody or StatementKind.LetterClosing)
            .ToList();

        var resume = new ResumeContent(
            profile.Name,
            Find(StatementKind.Headline) ?? profile.ExperienceItems[0].Title,
            Find(StatementKind.Summary) ?? profile.Summary,
            SelectSkills(written.CoreSkills, knownSkills),
            [
                .. profile.ExperienceItems.Select((item, index) =>
                {
                    var bullets = kept
                        .Where(x => x.Kind == StatementKind.Bullet && x.Position == index)
                        .Select(x => x.Text)
                        .ToList();
                    return new ResumeExperience(
                        item.Employer,
                        item.Title,
                        ProfileFacts.FormatPeriod(item.FromDate, item.ToDate, "Present"),
                        bullets.Count > 0 ? bullets : [item.Description],
                        item.Technologies);
                })
            ],
            [.. profile.EducationItems.Select(ProfileFacts.FormatEducation)],
            [.. profile.Languages.Select(x => $"{x.Language} ({x.Fluency})")],
            profile.Email,
            profile.Phone,
            profile.Location);

        var coverLetter = new CoverLetterContent(
            profile.Name,
            profile.Email,
            profile.Phone,
            profile.Location,
            job.Company,
            job.Title,
            "Dear Hiring Manager,",
            Find(StatementKind.LetterOpening)!,
            [.. kept.Where(x => x.Kind == StatementKind.LetterBody).Select(x => x.Text)],
            Find(StatementKind.LetterClosing) ?? "I look forward to hearing from you.",
            "Sincerely,");

        var keptChecks = kept.Select(x => checks[x.Id]).ToList();
        var validation = new ValidationReport(
            keptChecks.All(x => x.IsSupported),
            [.. keptChecks.Select(x => new ClaimCheck(x.Statement.Text, x.Evidence, x.IsSupported))],
            [.. keptChecks.SelectMany(x => x.Issues)]);

        return new ApplicationDraft(resume, coverLetter, validation);

        string? Find(StatementKind kind) => kept.FirstOrDefault(x => x.Kind == kind)?.Text;
    }

    private static List<string> SelectSkills(IReadOnlyList<string> selected, Dictionary<string, string> knownSkills)
    {
        var skills = selected
            // The facts name the proficiency too, and the model sometimes copies it: "C# (Advanced)".
            .Select(x => knownSkills.GetValueOrDefault(x.Split(" (")[0].Trim()))
            .OfType<string>()
            .Distinct()
            .ToList();

        return skills.Count > 0 ? skills : [.. knownSkills.Values];
    }

    private enum StatementKind
    {
        Headline,
        Summary,
        Bullet,
        LetterOpening,
        LetterBody,
        LetterClosing
    }

    /// <param name="Position">For a bullet, the index of the experience item it belongs to.</param>
    private sealed record Statement(int Id, StatementKind Kind, int Position, string Text);

    private sealed record StatementCheck(Statement Statement, string Evidence, IReadOnlyList<string> Issues)
    {
        public bool IsSupported => Issues.Count == 0;
    }
}
