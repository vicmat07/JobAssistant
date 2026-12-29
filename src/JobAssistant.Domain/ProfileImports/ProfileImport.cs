using JobAssistant.Domain.Common;

namespace JobAssistant.Domain.ProfileImports;

/// <summary>Turns the text of an uploaded document into a draft profile.</summary>
public class ProfileImport : OwnedEntity
{
    public ProfileImport(string fileName, string documentText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentText);

        Id = Guid.NewGuid();
        FileName = fileName;
        DocumentText = documentText;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    // For EF Core: the text of a finished import is gone, which the public constructor would not accept.
    private ProfileImport()
    {
    }

    public Guid Id { get; private set; }

    public string FileName { get; private set; } = null!;

    /// <summary>Only kept until the import is finished, because it is personal data that is not needed afterwards.</summary>
    public string? DocumentText { get; private set; }

    public ImportStatus Status { get; private set; } = ImportStatus.Pending;

    public string? Error { get; private set; }

    public Guid? CandidateProfileId { get; private set; }

    public IReadOnlyList<string> Warnings { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public void Complete(Guid candidateProfileId, IReadOnlyList<string> warnings)
    {
        Finish(ImportStatus.Completed);
        CandidateProfileId = candidateProfileId;
        Warnings = warnings;
    }

    public void Fail(string error)
    {
        Finish(ImportStatus.Failed);
        Error = error;
    }

    private void Finish(ImportStatus status)
    {
        if (Status != ImportStatus.Pending)
            throw new InvalidOperationException($"Import {Id} was already processed ({Status}).");

        Status = status;
        DocumentText = null;
        CompletedAt = DateTimeOffset.UtcNow;
    }
}

public enum ImportStatus
{
    Pending,
    Completed,
    Failed
}
