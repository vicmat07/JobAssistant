using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Work;
using Microsoft.Extensions.Options;

namespace JobAssistant.API.Common;

/// <summary>Processes queued job applications and profile imports, several at a time.</summary>
internal class WorkConsumer(
    IServiceScopeFactory scopeFactory,
    IWorkQueue queue,
    IOptions<ProcessingOptions> options,
    ILogger<WorkConsumer> logger) : BackgroundService
{
    // The queue only lives in memory, so unfinished work has to be queued again after a restart. This happens
    // before the API accepts requests; otherwise new work could be queued twice and processed in parallel.
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var type in Enum.GetValues<WorkType>())
            await TryAsync(type, async processor =>
            {
                foreach (var id in await processor.GetUnfinishedAsync(cancellationToken))
                    await queue.EnqueueAsync(new WorkItem(type, id), cancellationToken);
            }, $"requeue unfinished work of type {type}", cancellationToken);

        await base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Parallel.ForEachAsync(
            queue.DequeueAllAsync(stoppingToken),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, options.Value.MaxConcurrency),
                CancellationToken = stoppingToken
            },
            async (item, cancellationToken) =>
            {
                using var logScope = logger.BeginScope("Processing: {WorkItem}", item);
                using var activity = Telemetry.Activities.StartActivity($"Process {item.Type}")
                    ?.SetTag("jobassistant.work.id", item.Id);
                Telemetry.RunningWork.Add(1);
                try
                {
                    await TryAsync(item.Type, x => x.ProcessAsync(item.Id, cancellationToken), $"process {item}", cancellationToken);
                }
                finally
                {
                    Telemetry.RunningWork.Add(-1);
                }
            });

    // An exception that escapes a BackgroundService stops the whole API, so one bad item must not get that far.
    private async Task TryAsync(
        WorkType type, Func<IWorkProcessor, Task> action, string description, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await action(scope.ServiceProvider.GetServices<IWorkProcessor>().Single(x => x.Type == type));
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not {Description}", description);
        }
    }
}
