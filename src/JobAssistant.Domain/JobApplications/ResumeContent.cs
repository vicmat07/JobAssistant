namespace JobAssistant.Domain.JobApplications;

public record ResumeContent(
    string CandidateName,
    string Headline,
    string ProfessionalSummary,
    IReadOnlyList<string> CoreSkills,
    IReadOnlyList<ResumeExperience> Experience,
    IReadOnlyList<string> Education,
    IReadOnlyList<string> Languages,
    string? Email = null,
    string? Phone = null,
    string? Location = null);
