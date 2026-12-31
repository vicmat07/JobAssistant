using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Work;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Features.JobApplications.Commands.ApproveApplication;

/// <summary>Has the documents written for an application that is awaiting approval.</summary>
public class ApproveApplicationHandler(
    ApplicationDbContext context, IWorkQueue queue, ILogger<ApproveApplicationHandler> logger)
{
    public async Task<Result<ApplicationSubmissionDto>> HandleAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await context.DecideAsync(applicationId, x => x.Approve(), cancellationToken);
        if (result.IsSuccess)
        {
            logger.LogEvaluation("user_decision", 1, "approved", $"Application {applicationId}");
            await queue.EnqueueAsync(new WorkItem(WorkType.JobApplication, applicationId), CancellationToken.None);
        }

        return result;
    }
}
