using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Queries.ListApplications;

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
