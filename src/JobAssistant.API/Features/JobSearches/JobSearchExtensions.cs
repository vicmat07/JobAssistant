using JobAssistant.Domain.JobSearches;

namespace JobAssistant.API.Features.JobSearches;

public static class JobSearchExtensions
{
    public static JobSearch ToJobSearch(this CreateJobSearchRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new JobSearch(
            request.CandidateProfileId,
            request.Query.Trim(),
            string.IsNullOrWhiteSpace(request.Region) ? null : request.Region.Trim().ToLowerInvariant(),
            request.MaxResults,
            request.IntervalHours);
    }
}
