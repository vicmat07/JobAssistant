namespace JobAssistant.Application.Features.JobSearches.Running;

public interface IJobSearchRunner
{
    Task<IReadOnlyList<Guid>> GetDueAsync(CancellationToken cancellationToken);

    Task RunAsync(Guid jobSearchId, CancellationToken cancellationToken);
}
