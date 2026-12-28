using FluentValidation;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Services;

internal class ApplicationJobService(
    ApplicationDbContext context,
    IWorkQueue queue,
    IDocumentRenderer renderer,
    IValidator<ApplicationSubmission> validator) : IApplicationJobService
{
    private const int MaxListLength = 100;

    public async Task<Result<Guid>> CreateJobAsync(ApplicationSubmission applicationSubmission, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(applicationSubmission);

        var validation = await validator.ValidateAsync(applicationSubmission, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        if (await context.CheckProfileIsUsableAsync(applicationSubmission.CandidateProfileId, cancellationToken) is { } error)
            return error;
        
        context.ApplicationSubmissions.Add(applicationSubmission);
        await context.SaveChangesAsync(cancellationToken);

        // Only after saving: the consumer reads the submission as soon as it is queued. Not cancellable,
        // because the submission is already accepted at this point.
        await queue.EnqueueAsync(new WorkItem(WorkType.JobApplication, applicationSubmission.Id), CancellationToken.None);
        return applicationSubmission.Id;
    }

    public async Task<Result<ApplicationSubmissionDto>> GetJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var submission = await FindAsync(jobId, cancellationToken);

        return submission is null
            ? Error.NotFound($"Job application {jobId} was not found.")
            : ApplicationSubmissionDto.FromDomain(submission);
    }

    public async Task<IReadOnlyList<ApplicationSummaryDto>> ListAsync(
        Guid? candidateProfileId, SubmissionStatus? status, CancellationToken cancellationToken)
    {
        var submissions = await context.ApplicationSubmissions
            .AsNoTracking()
            .Where(x => candidateProfileId == null || x.CandidateProfileId == candidateProfileId)
            .Where(x => status == null || x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .Take(MaxListLength)
            .ToListAsync(cancellationToken);
        return [.. submissions.Select(ApplicationSummaryDto.FromDomain)];
    }

    public async Task<Result<ApplicationSubmissionDto>> ApproveAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var result = await DecideAsync(jobId, x => x.Approve(), cancellationToken);
        if (result.IsSuccess)
            await queue.EnqueueAsync(new WorkItem(WorkType.JobApplication, jobId), CancellationToken.None);
        return result;
    }

    public Task<Result<ApplicationSubmissionDto>> RejectAsync(Guid jobId, CancellationToken cancellationToken) =>
        DecideAsync(jobId, x => x.Reject(), cancellationToken);

    public async Task<Result<DocumentFile>> GetDocumentAsync(Guid jobId, DocumentType type, CancellationToken cancellationToken)
    {
        var submission = await FindAsync(jobId, cancellationToken);
        var draft = submission?.Drafts.MaxBy(x => x.CreatedAt);

        return type switch
        {
            DocumentType.FitReport when submission?.FitReport is { } report =>
                new DocumentFile("fit-report.docx", renderer.RenderFitReport(submission.JobInformation, report)),
            DocumentType.Resume when draft is not null =>
                new DocumentFile("resume.docx", renderer.RenderResume(draft.Resume)),
            DocumentType.CoverLetter when draft is not null =>
                new DocumentFile("cover-letter.docx", renderer.RenderCoverLetter(draft.CoverLetter)),
            _ => Error.NotFound($"No {type} document is available for job application {jobId}.")
        };
    }

    private async Task<Result<ApplicationSubmissionDto>> DecideAsync(
        Guid jobId, Action<ApplicationSubmission> decide, CancellationToken cancellationToken)
    {
        var submission = await context.ApplicationSubmissions
            .Include(x => x.Drafts)
            .SingleOrDefaultAsync(x => x.Id == jobId, cancellationToken);
        if (submission is null)
            return Error.NotFound($"Job application {jobId} was not found.");
        if (submission.Status != SubmissionStatus.AwaitingApproval)
            return Error.Conflict($"Job application {jobId} is not awaiting approval; its status is {submission.Status}.");

        try
        {
            decide(submission);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.Conflict($"Job application {jobId} was decided on by another request.");
        }

        return ApplicationSubmissionDto.FromDomain(submission);
    }

    private Task<ApplicationSubmission?> FindAsync(Guid jobId, CancellationToken cancellationToken) =>
        context.ApplicationSubmissions
            .AsNoTracking()
            .Include(x => x.Drafts)
            .SingleOrDefaultAsync(x => x.Id == jobId, cancellationToken);
}
