using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.UnitTests;

/// <summary>Keeps the evaluations that were logged.</summary>
internal class RecordingLogger<T> : ILogger<T>
{
    public List<Evaluation> Evaluations { get; } = [];

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (eventId.Name != "gen_ai.evaluation.result" || state is not IEnumerable<KeyValuePair<string, object?>> pairs)
            return;

        var values = pairs.ToDictionary(x => x.Key, x => x.Value);
        Evaluations.Add(new Evaluation(
            (string)values["gen_ai.evaluation.name"]!,
            (string)values["gen_ai.evaluation.score.label"]!,
            Math.Round((double)values["gen_ai.evaluation.score.value"]!, 2),
            formatter(state, exception)));
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
}

internal record Evaluation(string Name, string Label, double Score, string Message);
