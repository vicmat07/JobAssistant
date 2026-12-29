namespace JobAssistant.Application.Features.JobSearches.Running;

/// <summary>A job source could not be searched. The message is safe to show to API clients.</summary>
public class JobSourceException(string message, Exception? innerException = null) : Exception(message, innerException);
