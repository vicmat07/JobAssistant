using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Models;
using Microsoft.Extensions.Options;

namespace JobAssistant.API;

/// <summary>Runs the job searches that are due, one at a time so submitted jobs keep most of the model's capacity.</summary>
internal class JobSearchScheduler(
    IServiceScopeFactory scopeFactory,
    IOptions<JobSearchOptions> options,
    ILogger<JobSearchScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, options.Value.PollIntervalSeconds)));
        do
        {
            try
            {
                foreach (var jobSearchId in await UseRunnerAsync(x => x.GetDueAsync(stoppingToken)))
                    await UseRunnerAsync(async x =>
                    {
                        await x.RunAsync(jobSearchId, stoppingToken);
                        return true;
                    });
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not run the job searches that are due");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<T> UseRunnerAsync<T>(Func<IJobSearchRunner, Task<T>> action)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IJobSearchRunner>());
    }
}
