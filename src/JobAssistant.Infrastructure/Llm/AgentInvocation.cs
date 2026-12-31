using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using JobAssistant.Application.Common;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Infrastructure.Llm;

/// <summary>
/// Reports one invocation of an agent as a span, metrics and a log line, by the OpenTelemetry conventions for generative
/// AI. The chat client reports the model call inside it. Never add the prompt or the answer: they contain personal data.
/// </summary>
internal sealed class AgentInvocation : IDisposable
{
    private const double AlmostFull = 0.9;

    private readonly long _started = Stopwatch.GetTimestamp();
    private readonly Activity? _activity;
    private readonly string _agent;
    private readonly string _promptVersion;
    private readonly OllamaOptions _options;
    private readonly ILogger _logger;
    private UsageDetails? _usage;
    private string? _finishReason;

    public AgentInvocation(string agent, string systemPrompt, OllamaOptions options, ILogger logger)
    {
        _agent = agent;
        _options = options;
        _logger = logger;
        // Changes with the prompt, so that results before and after a change can be compared.
        _promptVersion = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(systemPrompt)))[..8];
        _activity = Telemetry.Activities.StartActivity($"invoke_agent {agent}")
            ?.SetTag("gen_ai.operation.name", "invoke_agent")
            .SetTag("gen_ai.agent.name", agent)
            .SetTag("gen_ai.request.model", options.Model)
            .SetTag("gen_ai.prompt.name", agent)
            .SetTag("gen_ai.prompt.version", _promptVersion);
    }

    /// <summary>Null when no model answered, because a guardrail blocked the input.</summary>
    public string? FinishReason => _finishReason;

    public void Answered(AgentResponse response)
    {
        _usage = response.Usage;
        _finishReason = response.FinishReason?.Value;
        if (_finishReason is not null)
            _activity?.SetTag("gen_ai.response.finish_reasons", new[] { _finishReason });
        _activity
            ?.SetTag("gen_ai.usage.input_tokens", _usage?.InputTokenCount)
            .SetTag("gen_ai.usage.output_tokens", _usage?.OutputTokenCount);
    }

    public void Finish(string? errorType = null)
    {
        var seconds = Stopwatch.GetElapsedTime(_started).TotalSeconds;
        var tags = new TagList
        {
            { "gen_ai.operation.name", "invoke_agent" },
            { "gen_ai.agent.name", _agent },
            { "gen_ai.request.model", _options.Model }
        };

        double? contextUsage = _usage is null || _options.ContextLength <= 0
            ? null
            : (double)((_usage.InputTokenCount ?? 0) + (_usage.OutputTokenCount ?? 0)) / _options.ContextLength;
        if (contextUsage is { } usage)
        {
            Telemetry.ContextUsage.Record(usage, tags);
            _activity?.SetTag("jobassistant.model.context.usage", usage);
        }

        if (errorType is not null)
        {
            tags.Add("error.type", errorType);
            _activity?.SetTag("error.type", errorType).SetStatus(ActivityStatusCode.Error);
        }
        Telemetry.AgentDuration.Record(seconds, tags);

        _logger.LogInformation(
            "Model call {ModelTask}: {ModelResult} after {Seconds:0.0} s, {InputTokens} tokens in, {OutputTokens} out, "
            + "{ContextPercent:0}% of the context, finish reason {FinishReason}, error {ErrorType}, {Model} with prompt {PromptVersion}",
            _agent, errorType is null ? "Succeeded" : "Failed", seconds, _usage?.InputTokenCount ?? 0,
            _usage?.OutputTokenCount ?? 0, (contextUsage ?? 0) * 100, _finishReason ?? "none", errorType ?? "none",
            _options.Model, _promptVersion);

        // Ollama does not report that it cut off the input.
        if (contextUsage >= AlmostFull || _finishReason == ChatFinishReason.Length.Value)
            _logger.LogWarning(
                "Model call {ModelTask} ran into the limit of the context window, so input or output may be cut off. Increase Ollama:ContextLength",
                _agent);
    }

    public void Dispose() => _activity?.Dispose();
}
