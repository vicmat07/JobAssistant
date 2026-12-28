namespace JobAssistant.Application.Abstractions;

/// <summary>Handles the queued work of one type.</summary>
public interface IWorkProcessor
{
    WorkType Type { get; }

    /// <summary>What still has work left to do, for example because the API was restarted.</summary>
    Task<IReadOnlyList<Guid>> GetUnfinishedAsync(CancellationToken cancellationToken);

    Task ProcessAsync(Guid id, CancellationToken cancellationToken);
}
