using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Common;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Services;

internal class ApplicationJobProcessor(
    ApplicationDbContext context,
    ICandidateProfileService profileService,
    JobMatcher matcher,
    ApplicationWriter writer,
    ILogger<ApplicationJobProcessor> logger) : IWorkProcessor
{
    public WorkType Type => WorkType.JobApplication;

    public async Task<IReadOnlyList<Guid>> GetUnfinishedAsync(CancellationToken cancellationToken) =>
        await context.ApplicationSubmissions
            .AsNoTracking()
            .Where(x => x.Status == SubmissionStatus.Pending || x.Status == SubmissionStatus.Approved)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task ProcessAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var submission = await context.ApplicationSubmissions
            .Include(x => x.Drafts)
            .SingleOrDefaultAsync(x => x.Id == jobId, cancellationToken);

        if (submission is not { Status: SubmissionStatus.Pending or SubmissionStatus.Approved })
        {
            logger.LogWarning("Skipping job {JobId}: it does not exist or has nothing left to do", jobId);
            return;
        }

        try
        {
            await RunAsync(submission, cancellationToken);
        }
        // On shutdown the status stays as it is, and the job continues from there at the next start.
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is not DbUpdateException)
        {
            logger.LogError(ex, "Job {JobId} failed", jobId);
            submission.Fail(ex is LlmException ? ex.Message : "An unexpected error occurred while processing the application.");
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task RunAsync(ApplicationSubmission submission, CancellationToken cancellationToken)
    {
        var profile = await profileService.GetByIdAsync(submission.CandidateProfileId, cancellationToken);
        if (!profile.IsSuccess)
        {
            submission.Fail(profile.Error.Message);
            return;
        }

        if (submission.Status == SubmissionStatus.Pending)
        {
            var (job, report) = await matcher.MatchAsync(submission.JobInformation, profile.Value, cancellationToken);
            submission.RecordMatch(job, report);
            // Makes the report available while the documents are still being written.
            await context.SaveChangesAsync(cancellationToken);
        }

        if (submission.Status == SubmissionStatus.Approved)
            submission.Complete(await writer.WriteAsync(
                submission.JobInformation, submission.FitReport!, profile.Value, cancellationToken));
    }
}
