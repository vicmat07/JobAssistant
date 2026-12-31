using System.Diagnostics;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Users;
using JobAssistant.Application.Common.Work;
using JobAssistant.Application.Features.JobApplications.Matching;
using JobAssistant.Application.Features.JobApplications.Writing;
using JobAssistant.Application.Features.Profiles.Queries.GetProfile;
using JobAssistant.Domain.JobApplications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Features.JobApplications;

internal class ApplicationJobProcessor(
    ApplicationDbContext context,
    CurrentUser currentUser,
    GetProfileHandler getProfile,
    JobMatcher matcher,
    ApplicationWriter writer,
    ILogger<ApplicationJobProcessor> logger) : IWorkProcessor
{
    public WorkType Type => WorkType.JobApplication;

    public async Task<IReadOnlyList<Guid>> GetUnfinishedAsync(CancellationToken cancellationToken) =>
        await context.ApplicationSubmissions
            .IgnoreQueryFilters() // The work of all users.
            .AsNoTracking()
            .Where(x => x.Status == SubmissionStatus.Pending || x.Status == SubmissionStatus.Approved)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task ProcessAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var submission = await context.ApplicationSubmissions
            .IgnoreQueryFilters()
            .Include(x => x.Drafts)
            .SingleOrDefaultAsync(x => x.Id == jobId, cancellationToken);

        if (submission is not { Status: SubmissionStatus.Pending or SubmissionStatus.Approved })
        {
            logger.LogWarning("Skipping job {JobId}: it does not exist or has nothing left to do", jobId);
            return;
        }

        currentUser.ActAs(submission.OwnerId);
        var started = Stopwatch.GetTimestamp();
        try
        {
            await RunAsync(submission, cancellationToken);
        }
        // On shutdown the status stays as it is, and the job continues from there at the next start.
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is not DbUpdateException)
        {
            Activity.Current?.SetStatus(ActivityStatusCode.Error);
            logger.LogError(ex, "Job {JobId} failed", jobId);
            submission.Fail(ex is LlmException ? ex.Message : "An unexpected error occurred while processing the application.");
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{WorkType} {WorkId} is now {Status} after {Seconds:0.0} s",
            Type, jobId, submission.Status, Stopwatch.GetElapsedTime(started).TotalSeconds);
    }

    private async Task RunAsync(ApplicationSubmission submission, CancellationToken cancellationToken)
    {
        var profile = await getProfile.HandleAsync(submission.CandidateProfileId, cancellationToken);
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
