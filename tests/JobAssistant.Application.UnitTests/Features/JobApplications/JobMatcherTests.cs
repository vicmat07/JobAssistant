using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.JobApplications.Matching;
using JobAssistant.Domain.JobApplications;
using NSubstitute;

namespace JobAssistant.Application.UnitTests.Features.JobApplications;

public class JobMatcherTests
{
    private static readonly JobInformation Job = new("Backend Developer", null, "We need C#", null, null, []);

    private readonly IAgent<AnalysisInput, AnalysisOutput> _analysis = Substitute.For<IAgent<AnalysisInput, AnalysisOutput>>();
    private readonly IAgent<MatchingInput, MatchingOutput> _matching = Substitute.For<IAgent<MatchingInput, MatchingOutput>>();
    private readonly RecordingLogger<JobMatcher> _logger = new();

    [Fact]
    public async Task Report_links_each_requirement_to_profile_evidence()
    {
        SetRequirements("C#", "Kubernetes", "Rust");
        _matching.ExecuteAsync(default!, default).ReturnsForAnyArgs(new MatchingOutput(
        [
            new RequirementResult(1, ["F1"], "Has it", RequirementVerdict.Met),
            new RequirementResult(2, ["F99"], "Invented", RequirementVerdict.Met)
        ]));

        var (_, report) = await MatchAsync();

        Assert.Equal([RequirementVerdict.Met, RequirementVerdict.Missing, RequirementVerdict.Missing], report.Requirements.Select(x => x.Verdict));
        Assert.Equal(new Evidence("Summary", "Engineer"), Assert.Single(report.Requirements[0].Evidence));
        Assert.Equal(33, report.FitScore);
        var evaluation = Assert.Single(_logger.Evaluations);
        Assert.Equal(("fit_evidence", "fail", 0.33), (evaluation.Name, evaluation.Label, evaluation.Score));
    }

    [Fact]
    public async Task Submitted_job_details_win_over_extracted_ones()
    {
        SetRequirements("C#");
        _matching.ExecuteAsync(default!, default).ReturnsForAnyArgs(new MatchingOutput([]));

        var (job, _) = await MatchAsync();

        Assert.Equal("Backend Developer", job.Title);
        Assert.Equal("Acme", job.Company);
        Assert.Null(job.Location);
    }

    [Fact]
    public async Task A_job_without_requirements_is_rejected()
    {
        SetRequirements();

        await Assert.ThrowsAsync<LlmException>(MatchAsync);
    }

    private void SetRequirements(params string[] names) =>
        _analysis.ExecuteAsync(default!, default).ReturnsForAnyArgs(new AnalysisOutput(
            "Other title", "Acme", " ", [.. names.Select(x => new JobRequirement(x, RequirementType.Required))]));

    private Task<(JobInformation Job, FitReport Report)> MatchAsync() =>
        new JobMatcher(_analysis, _matching, _logger).MatchAsync(Job, TestData.Profile, CancellationToken.None);
}
