using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.JobApplications;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.JobApplications;

internal static class ApplicationQueries
{
    public static Task<ApplicationSubmission?> FindApplicationAsync(
        this ApplicationDbContext context, Guid applicationId, CancellationToken cancellationToken) =>
        context.ApplicationSubmissions
            .AsNoTracking()
            .Include(x => x.Drafts)
            .SingleOrDefaultAsync(x => x.Id == applicationId, cancellationToken);

    /// <summary>Records what a person decided about an application that is awaiting approval.</summary>
    public static async Task<Result<ApplicationSubmissionDto>> DecideAsync(
        this ApplicationDbContext context,
        Guid applicationId,
        Action<ApplicationSubmission> decide,
        CancellationToken cancellationToken)
    {
        var submission = await context.ApplicationSubmissions
            .Include(x => x.Drafts)
            .SingleOrDefaultAsync(x => x.Id == applicationId, cancellationToken);
        if (submission is null)
            return NotFound(applicationId);
        if (submission.Status != SubmissionStatus.AwaitingApproval)
            return Error.Conflict($"Job application {applicationId} is not awaiting approval; its status is {submission.Status}.");

        try
        {
            decide(submission);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.Conflict($"Job application {applicationId} was decided on by another request.");
        }

        return ApplicationSubmissionDto.FromDomain(submission);
    }

    public static Error NotFound(Guid applicationId) => Error.NotFound($"Job application {applicationId} was not found.");
}
