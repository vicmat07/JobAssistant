using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Domain.UnitTests.JobApplications;

public class FitReportTests
{
    private static readonly Evidence[] SomeEvidence = [new("Skills", "C#")];

    [Fact]
    public void Score_is_the_share_of_the_points()
    {
        var report = FitReport.Create(
        [
            Assess("C#", RequirementType.Required, RequirementVerdict.Met),
            Assess("5 years", RequirementType.Required, RequirementVerdict.Partial),
            Assess("Docker", RequirementType.Optional, RequirementVerdict.Missing)
        ]);

        // (3 + 1.5 + 0) of (3 + 3 + 1) points
        Assert.Equal(64, report.FitScore);
        Assert.Equal(FitRecommendation.Possible, report.Recommendation);
        Assert.Equal(
            "Meets 1 of 2 required and 0 of 1 optional requirements. Partly met: 5 years. Missing: Docker.", report.Summary);
    }

    [Fact]
    public void Half_of_the_points_is_not_enough()
    {
        var report = FitReport.Create([Assess("C#", RequirementType.Required, RequirementVerdict.Partial)]);

        Assert.Equal(50, report.FitScore);
        Assert.False(report.MeetsMinimum());
    }

    [Fact]
    public void A_requirement_without_evidence_is_missing()
    {
        var assessment = RequirementAssessment.Create(
            new JobRequirement("C#", RequirementType.Required), RequirementVerdict.Met, "Sure", []);

        Assert.Equal(RequirementVerdict.Missing, assessment.Verdict);
        Assert.Equal(0, assessment.Points);
    }

    private static RequirementAssessment Assess(string name, RequirementType type, RequirementVerdict verdict) =>
        RequirementAssessment.Create(new JobRequirement(name, type), verdict, "", SomeEvidence);
}
