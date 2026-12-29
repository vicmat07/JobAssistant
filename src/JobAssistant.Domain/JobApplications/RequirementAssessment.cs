namespace JobAssistant.Domain.JobApplications;

public record RequirementAssessment(
    string Requirement,
    RequirementType Type,
    RequirementVerdict Verdict,
    string Explanation,
    IReadOnlyList<Evidence> Evidence,
    decimal Points,
    decimal MaxPoints)
{
    private const decimal RequiredWeight = 3;
    private const decimal OptionalWeight = 1;

    /// <summary>A requirement only counts as (partly) met when there is evidence for it.</summary>
    public static RequirementAssessment Create(
        JobRequirement requirement, RequirementVerdict verdict, string explanation, IReadOnlyList<Evidence> evidence)
    {
        if (verdict != RequirementVerdict.Missing && evidence.Count == 0)
        {
            verdict = RequirementVerdict.Missing;
            explanation = "The profile contains no evidence for this requirement.";
        }

        var maxPoints = requirement.RequirementType == RequirementType.Required ? RequiredWeight : OptionalWeight;
        var points = verdict switch
        {
            RequirementVerdict.Met => maxPoints,
            RequirementVerdict.Partial => maxPoints / 2,
            _ => 0
        };

        return new RequirementAssessment(
            requirement.Description, requirement.RequirementType, verdict, explanation, evidence, points, maxPoints);
    }
}

/// <param name="Source">The part of the profile the text comes from.</param>
public record Evidence(string Source, string Text);

public enum RequirementVerdict
{
    Met,
    Partial,
    Missing
}
