using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Models;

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

public record ApplicationSummaryDto(
    Guid Id,
    Guid CandidateProfileId,
    Guid? JobSearchId,
    SubmissionStatus Status,
    string? JobTitle,
    string? Company,
    string? Location,
    string? SourceUrl,
    int? FitScore,
    string? FitSummary,
    DateTimeOffset CreatedAt)
{
    public static ApplicationSummaryDto FromDomain(ApplicationSubmission submission) => new(
        submission.Id,
        submission.CandidateProfileId,
        submission.JobSearchId,
        submission.Status,
        submission.JobInformation.Title,
        submission.JobInformation.Company,
        submission.JobInformation.Location,
        submission.JobInformation.SourceUrl,
        submission.FitReport?.FitScore,
        submission.FitReport?.Summary,
        submission.CreatedAt);
}
