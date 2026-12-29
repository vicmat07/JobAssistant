using FluentValidation;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Work;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Commands.SubmitApplication;

public class SubmitApplicationHandler(
    ApplicationDbContext context,
    IWorkQueue queue,
    IValidator<ApplicationSubmission> validator)
{
    public async Task<Result<Guid>> HandleAsync(ApplicationSubmission submission, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(submission);

        var validation = await validator.ValidateAsync(submission, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        if (await context.CheckProfileIsUsableAsync(submission.CandidateProfileId, cancellationToken) is { } error)
            return error;

        context.ApplicationSubmissions.Add(submission);
        await context.SaveChangesAsync(cancellationToken);

        // Only after saving: the consumer reads the submission as soon as it is queued. Not cancellable,
        // because the submission is already accepted at this point.
        await queue.EnqueueAsync(new WorkItem(WorkType.JobApplication, submission.Id), CancellationToken.None);
        return submission.Id;
    }
}
