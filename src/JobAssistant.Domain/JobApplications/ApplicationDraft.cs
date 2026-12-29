namespace JobAssistant.Domain.JobApplications;

public class ApplicationDraft
{
    /// <summary>
    /// A draft whose fact check passed is approved; otherwise it stays in review so a person can look at the report.
    /// </summary>
    public ApplicationDraft(ResumeContent resume, CoverLetterContent coverLetter, ValidationReport validationReport)
    {
        ArgumentNullException.ThrowIfNull(resume);
        ArgumentNullException.ThrowIfNull(coverLetter);
        ArgumentNullException.ThrowIfNull(validationReport);

        Id = Guid.NewGuid();
        Resume = resume;
        CoverLetter = coverLetter;
        ValidationReport = validationReport;
        CreatedAt = DateTimeOffset.UtcNow;
        Status = validationReport.Passed ? DraftStatus.Approved : DraftStatus.InReview;
        ApprovedAt = validationReport.Passed ? CreatedAt : null;
    }

    private ApplicationDraft()
    {
    }

    public Guid Id { get; private set; }

    public DraftStatus Status { get; private set; }

    public ResumeContent Resume { get; private set; } = null!;

    public CoverLetterContent CoverLetter { get; private set; } = null!;

    public ValidationReport ValidationReport { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }
}

public enum DraftStatus
{
    InReview,
    Approved,
    Rejected
}
