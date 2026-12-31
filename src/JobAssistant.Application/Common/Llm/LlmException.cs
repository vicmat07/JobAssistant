namespace JobAssistant.Application.Common.Llm;

/// <summary>The model failed or returned unusable output. The message is safe to show to API clients.</summary>
public class LlmException(string message, Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>Groups failures in logs, metrics and traces.</summary>
    public string ErrorType { get; init; } = "invalid_output";
}

/// <summary>The model cannot be used at all right now, so trying other input is pointless.</summary>
public class LlmUnavailableException : LlmException
{
    public LlmUnavailableException(string message, Exception? innerException = null) : base(message, innerException) =>
        ErrorType = "unavailable";
}
