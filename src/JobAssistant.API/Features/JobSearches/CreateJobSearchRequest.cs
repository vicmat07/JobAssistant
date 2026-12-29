namespace JobAssistant.API.Features.JobSearches;

/// <param name="Query">A keyword such as a technology or job title.</param>
/// <param name="Region">A location Jobicy knows, such as "europe", "usa" or "portugal". Empty for everywhere.</param>
/// <param name="MaxResults">How many matching jobs each run offers for approval.</param>
public record CreateJobSearchRequest(
    Guid CandidateProfileId,
    string Query,
    string? Region = null,
    int MaxResults = 5,
    int IntervalHours = 24);
