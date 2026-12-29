namespace JobAssistant.Domain.Profiles;

public record ExperienceItem(
    Guid Id,
    string Employer,
    string Title,
    DateTime FromDate,
    DateTime? ToDate,
    string Description,
    ICollection<string> Technologies);