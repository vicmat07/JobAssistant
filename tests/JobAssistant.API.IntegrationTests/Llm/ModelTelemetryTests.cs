using System.Diagnostics;
using System.Runtime.CompilerServices;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Infrastructure.Llm;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobAssistant.API.IntegrationTests.Llm;

/// <summary>What is reported about a model call. Needs no database.</summary>
public sealed class ModelTelemetryTests : IDisposable
{
    private const string Secret = "Jane Doe";

    private readonly List<Activity> _spans = [];
    private readonly ActivityListener _listener;

    public ModelTelemetryTests()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = x => x.Name == Telemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = x =>
            {
                // Other tests use the same source at the same time.
                if (x.TraceId == Activity.Current?.TraceId || x.OperationName is "invoke_agent Probe" or "chat test-model")
                    lock (_spans) _spans.Add(x);
            }
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose() => _listener.Dispose();

    [Fact]
    public async Task A_call_reports_agent_model_and_tokens_but_no_content()
    {
        await ExecuteAsync(() => $$"""{"Text":"{{Secret}}"}""");

        var agent = _spans.Single(x => x.OperationName == "invoke_agent Probe");
        var chat = _spans.Single(x => x.OperationName == "chat test-model");
        Assert.Equal(agent.SpanId, chat.ParentSpanId);
        Assert.Equal("test-model", agent.GetTagItem("gen_ai.request.model"));
        Assert.Equal(700L, agent.GetTagItem("gen_ai.usage.input_tokens"));
        Assert.Equal(0.8, agent.GetTagItem("jobassistant.model.context.usage"));
        Assert.NotNull(chat.GetTagItem("gen_ai.response.time_to_first_chunk"));
        Assert.DoesNotContain(_spans.SelectMany(x => x.TagObjects), x => x.Value?.ToString()?.Contains(Secret) == true);
    }

    [Theory]
    [InlineData("invalid_output")]
    [InlineData("unavailable")]
    public async Task A_failure_reports_its_type_but_no_content(string expected)
    {
        await Assert.ThrowsAnyAsync<LlmException>(() => ExecuteAsync(() =>
            expected == "unavailable" ? throw new IOException("Connection lost") : $"Sorry, {Secret}"));

        var agent = _spans.Single(x => x.OperationName == "invoke_agent Probe");
        Assert.Equal(expected, agent.GetTagItem("error.type"));
        Assert.Equal((ActivityStatusCode.Error, null), (agent.Status, agent.StatusDescription));
        Assert.DoesNotContain(agent.TagObjects, x => x.Value?.ToString()?.Contains(Secret) == true);
    }

    private static Task<ProbeOutput> ExecuteAsync(Func<string> answer)
    {
        var client = new FakeChatClient(answer).AsBuilder()
            .Use(inner => new StreamingChatClient(inner))
            .UseOpenTelemetry(sourceName: Telemetry.Name)
            .Build();
        var options = Options.Create(new OllamaOptions { Model = "test-model", ContextLength = 1000, TimeoutSeconds = 10 });
        return new AgentFrameworkStructuredLlmClient(client, options, NullLogger<AgentFrameworkStructuredLlmClient>.Instance)
            .ExecuteAsync<ProbeOutput>("Prompt", new { Name = Secret });
    }

    private record ProbeOutput(string Text);

    private sealed class FakeChatClient(Func<string> answer) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Answers have to be streamed.");

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, answer());
            yield return new ChatResponseUpdate
            {
                FinishReason = ChatFinishReason.Stop,
                Contents = [new UsageContent(new UsageDetails { InputTokenCount = 700, OutputTokenCount = 100 })]
            };
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceType == typeof(ChatClientMetadata) ? new ChatClientMetadata("test", null, "test-model") : null;

        public void Dispose()
        {
        }
    }
}
