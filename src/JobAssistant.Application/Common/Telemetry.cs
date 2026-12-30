using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace JobAssistant.Application.Common;

/// <summary>
/// What the app reports about its background work, besides logs. Never add names, documents or other personal data.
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
}
