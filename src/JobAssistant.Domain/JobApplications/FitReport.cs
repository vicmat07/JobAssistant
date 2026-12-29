namespace JobAssistant.Domain.JobApplications;

/// <summary>Explains how well a candidate fits a job, requirement by requirement.</summary>
public record FitReport(
    int FitScore,
    FitRecommendation Recommendation,
    string Summary,
    IReadOnlyList<RequirementAssessment> Requirements,
    DateTimeOffset CreatedAt)
{
    public const int MinimumFitScore = 50;

    /// <summary>The score is the share of the available points, so every point can be traced to a requirement.</summary>
    public static FitReport Create(IReadOnlyList<RequirementAssessment> requirements)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        if (requirements.Count == 0)
            throw new ArgumentException("A fit report needs at least one requirement.", nameof(requirements));

        var score = (int)Math.Round(
            100 * requirements.Sum(x => x.Points) / requirements.Sum(x => x.MaxPoints), MidpointRounding.AwayFromZero);
        var recommendation = score switch
        {
            >= 75 => FitRecommendation.Strong,
            > MinimumFitScore => FitRecommendation.Possible,
            _ => FitRecommendation.Weak
        };

        return new FitReport(score, recommendation, Summarize(requirements), requirements, DateTimeOffset.UtcNow);
    }

    public bool MeetsMinimum() => FitScore > MinimumFitScore;

    private static string Summarize(IReadOnlyList<RequirementAssessment> requirements)
    {
        List<string> counts = [];
        foreach (var group in requirements.GroupBy(x => x.Type).OrderBy(x => x.Key))
            counts.Add($"{group.Count(x => x.Verdict == RequirementVerdict.Met)} of {group.Count()} {group.Key.ToString().ToLowerInvariant()}");

        return $"Meets {string.Join(" and ", counts)} requirements."
               + List("Partly met", RequirementVerdict.Partial)
               + List("Missing", RequirementVerdict.Missing);

        string List(string label, RequirementVerdict verdict)
        {
            var names = requirements.Where(x => x.Verdict == verdict).Select(x => x.Requirement.TrimEnd('.')).ToList();
            return names.Count == 0 ? string.Empty : $" {label}: {string.Join("; ", names)}.";
        }
    }
}

public enum FitRecommendation
{
    Strong,
    Possible,
    Weak
}
