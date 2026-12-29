using JobAssistant.Domain.Common;
using JobAssistant.Domain.JobSearches;

namespace JobAssistant.Domain.JobApplications;

/// <summary>
/// One job a candidate may apply to. It is matched against the profile first; the documents are written once
/// it is approved, either by its fit score or by a person.
/// </summary>
public class ApplicationSubmission : OwnedEntity
{
    private readonly List<ApplicationDraft> _drafts = [];

    public ApplicationSubmission(Guid candidateProfileId, JobInformation jobInformation)
    {
        ArgumentNullException.ThrowIfNull(jobInformation);

        Id = Guid.NewGuid();
        CandidateProfileId = candidateProfileId;
        JobInformation = jobInformation;
        Status = SubmissionStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    private ApplicationSubmission()
    {
    }

    public static ApplicationSubmission FromSearch(JobSearch search, string sourceJobId, JobInformation jobInformation)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceJobId);

        return new ApplicationSubmission(search.CandidateProfileId, jobInformation)
        {
            JobSearchId = search.Id,
            SourceJobId = sourceJobId
        };
    }

    public Guid Id { get; private set; }

    public Guid CandidateProfileId { get; private set; }

    /// <summary>The search that found the job, or null when it was submitted by hand.</summary>
    public Guid? JobSearchId { get; private set; }

    /// <summary>Identifies the job at its source, so a search does not offer it twice.</summary>
    public string? SourceJobId { get; private set; }

    public SubmissionStatus Status { get; private set; }

    public string? Error { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public JobInformation JobInformation { get; private set; } = null!;

    public FitReport? FitReport { get; private set; }

    public IReadOnlyCollection<ApplicationDraft> Drafts => _drafts;

    /// <summary>
    /// A submitted job with a good fit goes straight on to writing, a poor fit needs approval. A job found by a
    /// search always needs approval, and is set aside when the fit is poor.
    /// </summary>
    public void RecordMatch(JobInformation jobInformation, FitReport fitReport)
    {
        ArgumentNullException.ThrowIfNull(jobInformation);
        ArgumentNullException.ThrowIfNull(fitReport);
        EnsureStatus(SubmissionStatus.Pending);

        JobInformation = jobInformation;
        FitReport = fitReport;
        Status = (IsFromSearch: JobSearchId is not null, fitReport.MeetsMinimum()) switch
        {
            (true, false) => SubmissionStatus.NotMatched,
            (false, true) => SubmissionStatus.Approved,
            _ => SubmissionStatus.AwaitingApproval
        };
    }

    public void Approve()
    {
        EnsureStatus(SubmissionStatus.AwaitingApproval);
        Status = SubmissionStatus.Approved;
    }

    public void Reject()
    {
        EnsureStatus(SubmissionStatus.AwaitingApproval);
        Finish(SubmissionStatus.Rejected);
    }

    public void Complete(ApplicationDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        EnsureStatus(SubmissionStatus.Approved);

        _drafts.Add(draft);
        Finish(SubmissionStatus.Completed);
    }

    public void Fail(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        EnsureStatus(SubmissionStatus.Pending, SubmissionStatus.Approved);

        Error = error;
        Finish(SubmissionStatus.Failed);
    }

    private void Finish(SubmissionStatus status)
    {
        Status = status;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureStatus(params ReadOnlySpan<SubmissionStatus> allowed)
    {
        if (!allowed.Contains(Status))
            throw new InvalidOperationException($"This is not possible while submission {Id} is {Status}.");
    }
}

public enum SubmissionStatus
{
    /// <summary>Waiting to be matched against the profile.</summary>
    Pending,

    /// <summary>Matched; a person decides whether the documents are written.</summary>
    AwaitingApproval,

    /// <summary>The documents are being written.</summary>
    Approved,
    Completed,
    Rejected,

    /// <summary>Found by a search, but the fit was too low to offer it.</summary>
    NotMatched,
    Failed
}
