namespace JobAssistant.Application.Common.Llm;

public interface IStructuredLlmClient
{
    Task<TOutput> ExecuteAsync<TOutput>(string systemPrompt, object input, CancellationToken cancellationToken = default)
        where TOutput : class;
}