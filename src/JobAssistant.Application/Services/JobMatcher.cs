using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Agents;
using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Services;

/// <summary>Extracts the requirements of a job and reports how well the candidate meets them.</summary>
internal class JobMatcher(
    IAgent<AnalysisInput, AnalysisOutput> jobAnalysis,
    IAgent<MatchingInput, MatchingOutput> matching)
{
    public async Task<(JobInformation Job, FitReport Report)> MatchAsync(
        JobInformation submittedJob, CandidateProfileDto profile, CancellationToken cancellationToken)
    {
        var analysis = await jobAnalysis.ExecuteAsync(
            new AnalysisInput(submittedJob.Title, submittedJob.Company, submittedJob.Description), cancellationToken);
        if (analysis.Requirements.Count == 0)
            throw new LlmException("No requirements could be extracted from the job description.");

        // What was submitted wins over what the model extracted.
        var job = submittedJob with
        {
            Title = FirstNonEmpty(submittedJob.Title, analysis.Title),
            Company = FirstNonEmpty(submittedJob.Company, analysis.Company),
            Location = FirstNonEmpty(submittedJob.Location, analysis.Location),
            Requirements = analysis.Requirements
        };

        var facts = new ProfileFacts(profile, DateOnly.FromDateTime(DateTime.UtcNow));
        var match = await matching.ExecuteAsync(
            new MatchingInput(
                [.. job.Requirements.Select((x, index) => new NumberedRequirement(index + 1, x.Description))], facts.All),
            cancellationToken);

        var assessments = job.Requirements.Select((requirement, index) =>
            match.Results.FirstOrDefault(x => x.RequirementId == index + 1) is { } result
                ? RequirementAssessment.Create(requirement, result.Verdict, result.Explanation, facts.Resolve(result.FactIds))
                : RequirementAssessment.Create(requirement, RequirementVerdict.Missing, "The model did not assess this requirement.", []));

        return (job, FitReport.Create([.. assessments]));
    }

    private static string? FirstNonEmpty(string? first, string? second) =>
        !string.IsNullOrWhiteSpace(first) ? first : string.IsNullOrWhiteSpace(second) ? null : second;
}
