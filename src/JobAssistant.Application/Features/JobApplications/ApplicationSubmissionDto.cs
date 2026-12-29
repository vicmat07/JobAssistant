using JobAssistant.Application.Common;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications;

public record ApplicationSubmissionDto(
    Guid Id,
    Guid CandidateProfileId,
    Guid? JobSearchId,
    SubmissionStatus Status,
    string? Error,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    JobInformation JobInformation,
    FitReport? FitReport,
    IReadOnlyList<ApplicationDraftDto> Drafts)
{
    public static ApplicationSubmissionDto FromDomain(ApplicationSubmission submission) => new(
        submission.Id,
        submission.CandidateProfileId,
        submission.JobSearchId,
        submission.Status,
        submission.Error,
        submission.CreatedAt,
        submission.CompletedAt,
        submission.JobInformation,
        submission.FitReport,
        [
            .. submission.Drafts.Select(x => new ApplicationDraftDto(
                x.Id, x.Status, x.Resume, x.CoverLetter, x.ValidationReport, x.CreatedAt, x.ApprovedAt))
        ]);
}

public record ApplicationDraftDto(
    Guid Id,
    DraftStatus Status,
    ResumeContent Resume,
    CoverLetterContent CoverLetter,
    ValidationReport ValidationReport,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt);
