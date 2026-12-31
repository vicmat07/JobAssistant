using Microsoft.Extensions.AI;

namespace JobAssistant.Infrastructure.Llm;

/// <summary>
/// Streams every answer, even though callers wait for all of it. Only then can the time to the first token and the
/// speed of the model be measured.
/// </summary>
internal class StreamingChatClient(IChatClient innerClient) : DelegatingChatClient(innerClient)
{
    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);
}
