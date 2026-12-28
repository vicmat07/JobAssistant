using System.Threading.Channels;
using JobAssistant.Application.Abstractions;

namespace JobAssistant.Infrastructure.Services;

internal class WorkQueue : IWorkQueue
{
    private readonly Channel<WorkItem> _channel = Channel.CreateUnbounded<WorkItem>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    
    public ValueTask EnqueueAsync(WorkItem item, CancellationToken cancellationToken)
    {
        return _channel.Writer.WriteAsync(item, cancellationToken);
    }
    
    public IAsyncEnumerable<WorkItem> DequeueAllAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
