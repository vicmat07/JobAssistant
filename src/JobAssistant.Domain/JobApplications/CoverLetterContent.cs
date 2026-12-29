namespace JobAssistant.Domain.JobApplications;

public record CoverLetterContent(
    string CandidateName,
    string? Email,
    string? Phone,
    string? Location,
    string? Company,
    string? JobTitle,
    string Greeting,
    string Opening,
    IReadOnlyList<string> Body,
    string Closing,
    string SignOff);
