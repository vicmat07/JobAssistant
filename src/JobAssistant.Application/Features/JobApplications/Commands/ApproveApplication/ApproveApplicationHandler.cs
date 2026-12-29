using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Work;

namespace JobAssistant.Application.Features.JobApplications.Commands.ApproveApplication;

/// <summary>Has the documents written for an application that is awaiting approval.</summary>
public class ApproveApplicationHandler(ApplicationDbContext context, IWorkQueue queue)
{
    public async Task<Result<ApplicationSubmissionDto>> HandleAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await context.DecideAsync(applicationId, x => x.Approve(), cancellationToken);
        if (result.IsSuccess)
            await queue.EnqueueAsync(new WorkItem(WorkType.JobApplication, applicationId), CancellationToken.None);
        return result;
    }
}
