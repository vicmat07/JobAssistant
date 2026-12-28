namespace JobAssistant.Domain.Models;

public record JobRequirement(
    string Description,
    RequirementType RequirementType);

public enum RequirementType
{
    Required,
    Optional
}