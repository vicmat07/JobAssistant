using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.JobApplications.Writing;
using JobAssistant.Domain.JobApplications;
using NSubstitute;

namespace JobAssistant.Application.UnitTests.Features.JobApplications;

public class ApplicationWriterTests
{
    private readonly IAgent<WriterInput, WriterOutput> _writer = Substitute.For<IAgent<WriterInput, WriterOutput>>();
    private readonly IAgent<ReviewInput, ReviewOutput> _reviewer = Substitute.For<IAgent<ReviewInput, ReviewOutput>>();
    private readonly RecordingLogger<ApplicationWriter> _logger = new();
    private Func<ReviewStatement, ReviewResult> _review = x => Review(["F1"], true);

    public ApplicationWriterTests()
    {
        _writer.ExecuteAsync(default!, default).ReturnsForAnyArgs(new WriterOutput(
            "Backend Engineer", "Tailored summary", ["c#", "Kubernetes", "sql server (Advanced)"],
            [new WrittenExperience(0, ["Delivered APIs", "Led a team"]), new WrittenExperience(7, ["Invented job"])],
            "I am applying.", ["I built APIs."], "Let us talk."));
        _reviewer.ExecuteAsync(default!, default).ReturnsForAnyArgs(call => new ReviewOutput(
            [.. (call.Arg<ReviewInput>()?.Statements ?? []).Select(x => _review(x) with { StatementId = x.Id })]));
    }

    [Fact]
    public async Task Facts_in_the_resume_come_from_the_profile()
    {
        var resume = (await WriteAsync()).Resume;

        Assert.Equal(["C#", "SQL Server"], resume.CoreSkills);
        Assert.Equal(["Contoso", "Fabrikam"], resume.Experience.Select(x => x.Employer));
        Assert.Equal("Mar 2021 – Present", resume.Experience[0].Dates);
        Assert.Equal(["Kept the lights on"], resume.Experience[1].Bullets);
        Assert.Equal(["BSc, State University (Dec 2017)"], resume.Education);
        Assert.Equal("jane@example.com", resume.Email);
    }

    [Fact]
    public async Task Cover_letter_is_structured()
    {
        var letter = (await WriteAsync()).CoverLetter;

        Assert.Equal("Dear Hiring Manager,", letter.Greeting);
        Assert.Equal("I am applying.", letter.Opening);
        Assert.Equal(["I built APIs."], letter.Body);
        Assert.Equal("Let us talk.", letter.Closing);
        Assert.Equal(("Jane Doe", "Acme", "Developer"), (letter.CandidateName, letter.Company, letter.JobTitle));
    }

    [Fact]
    public async Task Unsupported_resume_text_is_replaced_by_the_profile()
    {
        SetUnsupported("Led a team", "Tailored summary");

        var draft = await WriteAsync();

        Assert.Equal(["Delivered APIs"], draft.Resume.Experience[0].Bullets);
        Assert.Equal("Engineer", draft.Resume.ProfessionalSummary);
        Assert.Equal(DraftStatus.Approved, draft.Status);
        await _writer.Received(1).ExecuteAsync(
            Arg.Is<WriterInput>(x => x!.Corrections.Any(c => c.Contains("Led a team"))), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Unsupported_letter_text_needs_review()
    {
        SetUnsupported("I built APIs.");

        var draft = await WriteAsync();

        Assert.Equal(DraftStatus.InReview, draft.Status);
        Assert.Contains("I built APIs.", Assert.Single(draft.ValidationReport.Issues));
        await _writer.ReceivedWithAnyArgs(2).ExecuteAsync(default!, default);
    }

    [Fact]
    public async Task A_supported_claim_has_to_cite_an_existing_fact()
    {
        SetReview(_ => Review(["F99"], true));

        Assert.Equal(DraftStatus.InReview, (await WriteAsync()).Status);
    }

    [Fact]
    public async Task Statements_the_review_skipped_are_not_trusted()
    {
        _reviewer.ExecuteAsync(default!, default).ReturnsForAnyArgs(new ReviewOutput([]));

        Assert.Equal(DraftStatus.InReview, (await WriteAsync()).Status);
    }

    [Fact]
    public async Task Every_fact_check_is_reported_without_quoting_the_documents()
    {
        SetUnsupported("I built APIs.");

        await WriteAsync();

        Assert.Equal(2, _logger.Evaluations.Count);
        Assert.All(_logger.Evaluations, x =>
        {
            Assert.Equal(("fact_check", "fail", 0.88), (x.Name, x.Label, x.Score));
            Assert.DoesNotContain("APIs", x.Message);
        });
    }

    [Fact]
    public async Task Intentions_need_no_evidence()
    {
        SetReview(_ => new ReviewResult(0, [new ReviewedClaim("Eager to talk", ClaimKind.Intention, [], false)]));

        Assert.Equal(DraftStatus.Approved, (await WriteAsync()).Status);
    }

    private static ReviewResult Review(IReadOnlyList<string> factIds, bool supported) =>
        new(0, [new ReviewedClaim("A claim", ClaimKind.Background, factIds, supported)]);

    private void SetUnsupported(params string[] texts) => SetReview(x => texts.Contains(x.Text)
        ? Review([], false)
        : Review(["F1"], true));

    private void SetReview(Func<ReviewStatement, ReviewResult> review) => _review = review;

    private Task<ApplicationDraft> WriteAsync() => new ApplicationWriter(_writer, _reviewer, _logger).WriteAsync(
        new JobInformation("Developer", "Acme", "We need C#", null, null, []),
        FitReport.Create([RequirementAssessment.Create(
            new JobRequirement("C#", RequirementType.Required), RequirementVerdict.Met, "", [new Evidence("Skills", "C#")])]),
        TestData.Profile,
        CancellationToken.None);
}
