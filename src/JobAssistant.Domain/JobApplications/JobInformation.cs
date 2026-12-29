namespace JobAssistant.Domain.JobApplications;

public record JobInformation(
    string? Title,
    string? Company,
    string Description,
    string? SourceUrl,
    string? Location,
    IReadOnlyList<JobRequirement> Requirements);
