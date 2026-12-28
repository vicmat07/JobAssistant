namespace JobAssistant.Application.Abstractions;

public interface IWorkQueue
{
    ValueTask EnqueueAsync(WorkItem item, CancellationToken cancellationToken);
    
    IAsyncEnumerable<WorkItem> DequeueAllAsync(CancellationToken cancellationToken);
}

public readonly record struct WorkItem(WorkType Type, Guid Id);

public enum WorkType
{
    JobApplication,
    ProfileImport
}
