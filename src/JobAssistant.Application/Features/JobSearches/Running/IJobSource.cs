namespace JobAssistant.Application.Features.JobSearches.Running;

public interface IJobSource
{
    /// <exception cref="JobSourceException">The source could not be searched.</exception>
    Task<IReadOnlyList<JobListing>> SearchAsync(string query, string? region, CancellationToken cancellationToken);
}

/// <param name="SourceId">Unique across all sources, for example "jobicy:123".</param>
/// <param name="Description">Plain text.</param>
public sealed record JobListing(
    string SourceId, string Title, string? Company, string? Location, string? Url, string Description);
