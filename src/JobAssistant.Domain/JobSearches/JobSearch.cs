using JobAssistant.Domain.Common;

namespace JobAssistant.Domain.JobSearches;

/// <summary>A recurring search for jobs that fit a candidate. It keeps running until it is deactivated.</summary>
public class JobSearch : OwnedEntity
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(15);

    public JobSearch(Guid candidateProfileId, string query, string? region, int maxResults, int intervalHours)
    {
        Id = Guid.NewGuid();
        CandidateProfileId = candidateProfileId;
        Query = query;
        Region = region;
        MaxResults = maxResults;
        IntervalHours = intervalHours;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
        NextRunAt = CreatedAt;
    }

    public Guid Id { get; private set; }

    public Guid CandidateProfileId { get; private set; }

    public string Query { get; private set; }

    public string? Region { get; private set; }

    /// <summary>How many matching jobs one run offers for approval.</summary>
    public int MaxResults { get; private set; }

    public int IntervalHours { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset NextRunAt { get; private set; }

    /// <summary>When the last successful run finished.</summary>
    public DateTimeOffset? LastRunAt { get; private set; }

    public string? LastError { get; private set; }

    /// <summary>Starts the search again, beginning with a run right away.</summary>
    public void Activate(DateTimeOffset now)
    {
        IsActive = true;
        NextRunAt = now;
    }

    public void Deactivate() => IsActive = false;

    public void CompleteRun(DateTimeOffset now)
    {
        LastRunAt = now;
        LastError = null;
        NextRunAt = now.AddHours(IntervalHours);
    }

    public void FailRun(string error, DateTimeOffset now)
    {
        LastError = error;
        NextRunAt = now + RetryDelay;
    }
}
