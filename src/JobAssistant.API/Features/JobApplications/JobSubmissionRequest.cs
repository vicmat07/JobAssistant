using System.ComponentModel.DataAnnotations;

namespace JobAssistant.API.Features.JobApplications;

public record JobSubmissionRequest(
    [Required(AllowEmptyStrings = false)] string JobDescription,
    Guid CandidateProfileId,
    string? CompanyName = null,
    string? JobTitle = null,
    string? JobUrl = null);