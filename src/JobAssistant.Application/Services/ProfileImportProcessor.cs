using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Agents;
using JobAssistant.Application.Common;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Services;

internal class ProfileImportProcessor(
    ApplicationDbContext context,
    IAgent<ExtractionInput, ExtractionOutput> extraction,
    ILogger<ProfileImportProcessor> logger) : IWorkProcessor
{
    public WorkType Type => WorkType.ProfileImport;

    public async Task<IReadOnlyList<Guid>> GetUnfinishedAsync(CancellationToken cancellationToken) =>
        await context.ProfileImports
            .AsNoTracking()
            .Where(x => x.Status == ImportStatus.Pending)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task ProcessAsync(Guid id, CancellationToken cancellationToken)
    {
        var import = await context.ProfileImports.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (import is not { Status: ImportStatus.Pending, DocumentText: { } text })
        {
            logger.LogWarning("Skipping import {ImportId}: it does not exist or was already processed", id);
            return;
        }

        try
        {
            var contact = ContactDetails.Extract(text);
            var output = await extraction.ExecuteAsync(new ExtractionInput(contact.RemainingText), cancellationToken);
            if (output.Experience.Count == 0 && output.Skills.Count == 0)
                throw new LlmException("No work experience or skills were found. Is this document a resume?");

            var builder = new ProfileDraftBuilder(contact.RemainingText);
            var profile = builder.Build(output, contact.Email, contact.Phone);
            context.CandidateProfiles.Add(profile);
            import.Complete(profile.Id, builder.Warnings);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Import {ImportId} failed", id);
            import.Fail(ex is LlmException ? ex.Message : "An unexpected error occurred while importing the document.");
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
