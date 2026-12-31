using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace JobAssistant.Application.Common;

/// <summary>
/// What the app reports about its background work and its use of the model, besides logs. Names that start with gen_ai
/// come from the OpenTelemetry conventions for generative AI. Never add names, documents or other personal data.
/// </summary>
public static class Telemetry
{
    public const string Name = "JobAssistant";

    /// <summary>Groups everything that happens for one piece of background work.</summary>
    public static readonly ActivitySource Activities = new(Name);

    private static readonly Meter Meter = new(Name);

    public static readonly UpDownCounter<int> WaitingWork = Meter.CreateUpDownCounter<int>(
        "jobassistant.work.waiting", description: "Applications and imports that wait for their turn");

    public static readonly UpDownCounter<int> RunningWork = Meter.CreateUpDownCounter<int>(
        "jobassistant.work.running", description: "Applications and imports that are being processed");

    public static readonly Histogram<double> AgentDuration = Meter.CreateHistogram(
        "gen_ai.invoke_agent.duration", "s", "Time an agent took, including guardrails and reading the answer",
        advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300, 600, 1800] });

    public static readonly Histogram<double> ContextUsage = Meter.CreateHistogram(
        "jobassistant.model.context.usage", "1", "Part of the context window that a model call used",
        advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1] });

    public static readonly Histogram<double> EvaluationScore = Meter.CreateHistogram(
        "jobassistant.evaluation.score", "1", "How good the answers of the model were, from 0 to 1",
        advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 0.99, 1] });

    /// <summary>Groups the agents that work together on one result.</summary>
    public static Activity? StartWorkflow(string name) =>
        Activities.StartActivity($"invoke_workflow {name}")
            ?.SetTag("gen_ai.operation.name", "invoke_workflow")
            .SetTag("gen_ai.agent.name", name);
}
