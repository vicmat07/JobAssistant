using JobAssistant.Application.Common;
using JobAssistant.Domain.ProfileImports;

namespace JobAssistant.Application.Features.ProfileImports;

/// <param name="CandidateProfileId">The draft profile, once the import is completed.</param>
/// <param name="Warnings">What to check before the draft is approved.</param>
public record ProfileImportDto(
    Guid Id,
    string FileName,
    ImportStatus Status,
    string? Error,
    Guid? CandidateProfileId,
    IReadOnlyList<string> Warnings,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt)
{
    public static ProfileImportDto FromDomain(ProfileImport import) => new(
        import.Id,
        import.FileName,
        import.Status,
        import.Error,
        import.CandidateProfileId,
        [.. import.Warnings],
        import.CreatedAt,
        import.CompletedAt);
}
