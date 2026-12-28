using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Services;

internal class ProfileImportService(
    ApplicationDbContext context,
    IDocumentTextExtractor textExtractor,
    IWorkQueue queue) : IProfileImportService
{
    // Keeps the document and the extracted profile inside the model's context window.
    private const int MaxTextLength = 20_000;
    private const int MaxFileNameLength = 255;

    public async Task<Result<ProfileImportDto>> CreateAsync(string fileName, byte[] document, CancellationToken cancellationToken)
    {
        var text = textExtractor.Extract(document);
        if (!text.IsSuccess)
            return text.Error;
        if (text.Value.Length > MaxTextLength)
            return Error.Validation("file", $"The document has too much text; at most {MaxTextLength} characters are supported.");

        // Only a label: the file itself is not stored.
        var name = Path.GetFileName(fileName);
        name = string.IsNullOrWhiteSpace(name) ? "document.pdf" : name[..Math.Min(name.Length, MaxFileNameLength)];

        var import = new ProfileImport(name, text.Value);
        context.ProfileImports.Add(import);
        await context.SaveChangesAsync(cancellationToken);
        await queue.EnqueueAsync(new WorkItem(WorkType.ProfileImport, import.Id), CancellationToken.None);

        return ProfileImportDto.FromDomain(import);
    }

    public async Task<Result<ProfileImportDto>> GetAsync(Guid importId, CancellationToken cancellationToken)
    {
        var import = await context.ProfileImports.AsNoTracking().SingleOrDefaultAsync(x => x.Id == importId, cancellationToken);
        return import is null
            ? Error.NotFound($"Profile import {importId} was not found.")
            : ProfileImportDto.FromDomain(import);
    }
}
