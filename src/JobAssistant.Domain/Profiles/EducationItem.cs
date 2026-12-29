namespace JobAssistant.Domain.Profiles;

public record EducationItem(
    Guid Id,
    string Institution,
    string Description,
    DateTime? FromDate,
    DateTime? ToDate);