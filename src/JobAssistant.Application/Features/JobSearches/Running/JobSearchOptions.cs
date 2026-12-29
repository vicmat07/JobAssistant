using JobAssistant.Domain.JobSearches;

namespace JobAssistant.Application.Features.JobSearches.Running;

public class JobSearchOptions
{
    public const string Name = "JobSearch";

    /// <summary>Limits how long a run can take: every evaluated listing is analyzed by the model.</summary>
    public int MaxEvaluationsPerRun { get; set; } = 15;

    public int PollIntervalSeconds { get; set; } = 15;
}
