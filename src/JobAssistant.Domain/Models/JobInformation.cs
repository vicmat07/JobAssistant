namespace JobAssistant.Domain.Models;

public record JobInformation(
    string? Title,
    string? Company,
    string Description,
    string? SourceUrl,
    string? Location,
    IReadOnlyList<JobRequirement> Requirements);
