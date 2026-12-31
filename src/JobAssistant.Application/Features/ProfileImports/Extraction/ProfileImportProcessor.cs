using System.Diagnostics;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Users;
using JobAssistant.Application.Common.Work;
using JobAssistant.Domain.ProfileImports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Features.ProfileImports.Extraction;

internal class ProfileImportProcessor(
    ApplicationDbContext context,
    CurrentUser currentUser,
    IAgent<ExtractionInput, ExtractionOutput> extraction,
    ILogger<ProfileImportProcessor> logger) : IWorkProcessor
{
    public WorkType Type => WorkType.ProfileImport;

    public async Task<IReadOnlyList<Guid>> GetUnfinishedAsync(CancellationToken cancellationToken) =>
        await context.ProfileImports
            .IgnoreQueryFilters() // The work of all users.
            .AsNoTracking()
            .Where(x => x.Status == ImportStatus.Pending)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task ProcessAsync(Guid id, CancellationToken cancellationToken)
    {
        var import = await context.ProfileImports
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (import is not { Status: ImportStatus.Pending, DocumentText: { } text })
        {
            logger.LogWarning("Skipping import {ImportId}: it does not exist or was already processed", id);
            return;
        }

        currentUser.ActAs(import.OwnerId);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var contact = ContactDetails.Extract(text);
            var output = await extraction.ExecuteAsync(new ExtractionInput(contact.RemainingText), cancellationToken);
            if (output.Experience.Count == 0 && output.Skills.Count == 0)
                throw new LlmException("No work experience or skills were found. Is this document a resume?");

            var builder = new ProfileDraftBuilder(contact.RemainingText);
            var profile = builder.Build(output, contact.Email, contact.Phone);
            logger.LogEvaluation(
                "extraction_accuracy", builder.FoundValues, builder.CheckedValues, "extracted values are in the document");
            context.CandidateProfiles.Add(profile);
            import.Complete(profile.Id, builder.Warnings);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            Activity.Current?.SetStatus(ActivityStatusCode.Error);
            logger.LogError(ex, "Import {ImportId} failed", id);
            import.Fail(ex is LlmException ? ex.Message : "An unexpected error occurred while importing the document.");
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{WorkType} {WorkId} is now {Status} after {Seconds:0.0} s",
            Type, id, import.Status, Stopwatch.GetElapsedTime(started).TotalSeconds);
    }
}
