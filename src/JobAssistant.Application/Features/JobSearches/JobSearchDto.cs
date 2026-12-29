using JobAssistant.Domain.JobSearches;

namespace JobAssistant.Application.Features.JobSearches;

public record JobSearchDto(
    Guid Id,
    Guid CandidateProfileId,
    string Query,
    string? Region,
    int MaxResults,
    int IntervalHours,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? NextRunAt,
    DateTimeOffset? LastRunAt,
    string? LastError)
{
    public static JobSearchDto FromDomain(JobSearch search) => new(
        search.Id,
        search.CandidateProfileId,
        search.Query,
        search.Region,
        search.MaxResults,
        search.IntervalHours,
        search.IsActive,
        search.CreatedAt,
        search.IsActive ? search.NextRunAt : null,
        search.LastRunAt,
        search.LastError);
}
