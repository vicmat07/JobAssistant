using System.Threading.Channels;
using System.Runtime.CompilerServices;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Work;

namespace JobAssistant.Infrastructure.Work;

internal class WorkQueue : IWorkQueue
{
    private readonly Channel<WorkItem> _channel = Channel.CreateUnbounded<WorkItem>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    
    public async ValueTask EnqueueAsync(WorkItem item, CancellationToken cancellationToken)
    {
        Telemetry.WaitingWork.Add(1); // Before the item can be taken from the queue.
        await _channel.Writer.WriteAsync(item, cancellationToken);
    }
    
    public async IAsyncEnumerable<WorkItem> DequeueAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            Telemetry.WaitingWork.Add(-1);
            yield return item;
        }
    }
}
