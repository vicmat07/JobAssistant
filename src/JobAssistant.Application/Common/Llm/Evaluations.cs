using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Common.Llm;

/// <summary>
/// Reports how good an answer of the model was, as the event that OpenTelemetry defines for it. Explanations must not
/// quote the answer, because it contains personal data.
/// </summary>
internal static class Evaluations
{
    private static readonly EventId ResultEvent = new(1, "gen_ai.evaluation.result");

    /// <summary>Scores by the part of the answer that held up. Passes when all of it did.</summary>
    public static void LogEvaluation(this ILogger logger, string name, int good, int total, string what)
    {
        if (total > 0)
            logger.LogEvaluation(name, (double)good / total, good == total ? "pass" : "fail", $"{good} of {total} {what}");
    }

    public static void LogEvaluation(this ILogger logger, string name, double score, string label, string explanation)
    {
        Telemetry.EvaluationScore.Record(score, new KeyValuePair<string, object?>("gen_ai.evaluation.name", name));
        logger.LogInformation(
            ResultEvent,
            "Evaluation {gen_ai.evaluation.name}: {gen_ai.evaluation.score.label} with a score of {gen_ai.evaluation.score.value:0.00} ({gen_ai.evaluation.explanation})",
            name, label, score, explanation);
    }
}
