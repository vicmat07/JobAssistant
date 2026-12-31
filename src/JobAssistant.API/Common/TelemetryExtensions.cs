using System.Diagnostics;
using AgentGuard.Core.Telemetry;
using JobAssistant.Application.Common;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace JobAssistant.API.Common;

internal static class TelemetryExtensions
{
    /// <summary>
    /// Sends logs, metrics and traces to the address in OTEL_EXPORTER_OTLP_ENDPOINT. Does nothing without it.
    /// </summary>
    public static void AddTelemetry(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            return;

        builder.Services.AddOpenTelemetry()
            .WithLogging(null, options => options.IncludeFormattedMessage = true)
            .WithMetrics(metrics => metrics
                .AddMeter(Telemetry.Name, AgentGuardTelemetry.SourceName, "System.Runtime")
                .AddAspNetCoreInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(Telemetry.Name, AgentGuardTelemetry.SourceName)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation()
                .SetSampler(new ParentBasedSampler(new RequestsAndWorkSampler())))
            .UseOtlpExporter();
    }

    /// <summary>
    /// Leaves out calls that belong to no request or work, such as the query for due searches every few seconds.
    /// </summary>
    private class RequestsAndWorkSampler : Sampler
    {
        public override SamplingResult ShouldSample(in SamplingParameters samplingParameters) =>
            new(samplingParameters.Kind == ActivityKind.Client ? SamplingDecision.Drop : SamplingDecision.RecordAndSample);
    }
}
