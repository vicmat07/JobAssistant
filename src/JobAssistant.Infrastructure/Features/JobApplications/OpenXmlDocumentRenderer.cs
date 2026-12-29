using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using JobAssistant.Application.Features.JobApplications.Queries.GetDocument;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Infrastructure.Features.JobApplications;

internal sealed class OpenXmlDocumentRenderer : IDocumentRenderer
{
    public byte[] RenderFitReport(JobInformation job, FitReport report) => Render(body =>
    {
        Add(body, "Fit report", true, "36");
        AddIfPresent(body, JoinPresent(" at ", job.Title, job.Company), true, "26");
        AddIfPresent(body, job.Location);
        AddIfPresent(body, job.SourceUrl);
        Add(body, $"Fit score: {report.FitScore} / 100 ({report.Recommendation} fit)", true, "26", spacingBefore: "200");
        Add(body, report.Summary);

        foreach (var group in report.Requirements.GroupBy(x => x.Type).OrderBy(x => x.Key))
        {
            AddHeading(body, $"{group.Key} requirements");
            foreach (var item in group)
            {
                Add(body, $"{item.Verdict}: {item.Requirement} ({item.Points:0.#} of {item.MaxPoints:0.#} points)", true, spacingBefore: "120");
                AddIfPresent(body, item.Explanation);
                foreach (var evidence in item.Evidence) Add(body, $"• {evidence.Source}: {evidence.Text}");
            }
        }
    });

    public byte[] RenderResume(ResumeContent resume) => Render(body =>
    {
        Add(body, resume.CandidateName, true, "36");
        AddIfPresent(body, JoinPresent(" | ", resume.Email, resume.Phone, resume.Location));
        AddIfPresent(body, resume.Headline, true, "26");
        AddIfPresent(body, resume.ProfessionalSummary);
        AddSection(body, "Core Skills", resume.CoreSkills.Count > 0 ? [string.Join(" • ", resume.CoreSkills)] : []);

        AddHeading(body, "Professional Experience");
        foreach (var exp in resume.Experience)
        {
            Add(body, $"{exp.Title} | {exp.Employer} | {exp.Dates}", true);
            foreach (var bullet in exp.Bullets) Add(body, "• " + bullet);
            if (exp.Technologies.Count > 0) Add(body, "Technologies: " + string.Join(", ", exp.Technologies));
        }

        AddSection(body, "Education", resume.Education);
        AddSection(body, "Languages", resume.Languages);
    });

    public byte[] RenderCoverLetter(CoverLetterContent letter) => Render(body =>
    {
        const string spacing = "160";

        AddIfPresent(body, letter.CandidateName, true, "28");
        AddIfPresent(body, JoinPresent(" | ", letter.Email, letter.Phone, letter.Location), spacingAfter: "320");
        if (!string.IsNullOrWhiteSpace(letter.JobTitle))
            Add(body, "Application for " + JoinPresent(" at ", letter.JobTitle, letter.Company), true, spacingAfter: spacing);

        foreach (var paragraph in (string[])[letter.Greeting, letter.Opening, .. letter.Body, letter.Closing, letter.SignOff])
            foreach (var line in paragraph.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                Add(body, line, spacingAfter: spacing);

        // Letters written before they were structured already end with the name.
        if (!string.IsNullOrWhiteSpace(letter.SignOff)) Add(body, letter.CandidateName);
    });

    private static byte[] Render(Action<Body> write)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var body = new Body();
            document.AddMainDocumentPart().Document = new Document(body);
            write(body);
        }

        return stream.ToArray();
    }

    private static string JoinPresent(string separator, params string?[] values) =>
        string.Join(separator, values.Where(x => !string.IsNullOrWhiteSpace(x)));

    private static void AddSection(Body body, string heading, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0) return;
        AddHeading(body, heading);
        foreach (var line in lines) Add(body, line);
    }

    private static void AddHeading(Body body, string text) => Add(body, text, true, "26", spacingBefore: "200");

    private static void AddIfPresent(
        Body body, string? text, bool bold = false, string size = "22", string spacingAfter = "80")
    {
        if (!string.IsNullOrWhiteSpace(text)) Add(body, text, bold, size, spacingAfter: spacingAfter);
    }

    private static void Add(
        Body body, string text, bool bold = false, string size = "22", string spacingBefore = "0", string spacingAfter = "80")
    {
        // Set through properties, which puts the elements in the order the schema requires.
        var props = new RunProperties { FontSize = new FontSize { Val = size } };
        if (bold) props.Bold = new Bold();

        body.Append(new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { Before = spacingBefore, After = spacingAfter }),
            new Run(props, new Text(text) { Space = SpaceProcessingModeValues.Preserve })));
    }
}
