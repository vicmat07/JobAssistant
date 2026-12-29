namespace JobAssistant.Domain.JobApplications;

public record ResumeExperience(
    string Employer,
    string Title,
    string Dates,
    IReadOnlyList<string> Bullets,
    IReadOnlyList<string> Technologies);
