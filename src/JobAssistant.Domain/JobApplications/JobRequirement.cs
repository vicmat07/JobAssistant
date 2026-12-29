namespace JobAssistant.Domain.JobApplications;

public record JobRequirement(
    string Description,
    RequirementType RequirementType);

public enum RequirementType
{
    Required,
    Optional
}