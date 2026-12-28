using JobAssistant.API.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.API.Extensions;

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
