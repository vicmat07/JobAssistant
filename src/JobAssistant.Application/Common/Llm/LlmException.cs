namespace JobAssistant.Application.Common.Llm;

/// <summary>The model failed or returned unusable output. The message is safe to show to API clients.</summary>
public class LlmException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>The model cannot be used at all right now, so trying other input is pointless.</summary>
public class LlmUnavailableException(string message, Exception? innerException = null) : LlmException(message, innerException);
