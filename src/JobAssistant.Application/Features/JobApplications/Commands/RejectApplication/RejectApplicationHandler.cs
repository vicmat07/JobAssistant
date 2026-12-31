using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Persistence;
using Microsoft.Extensions.Logging;

namespace JobAssistant.Application.Features.JobApplications.Commands.RejectApplication;

public class RejectApplicationHandler(ApplicationDbContext context, ILogger<RejectApplicationHandler> logger)
{
    public async Task<Result<ApplicationSubmissionDto>> HandleAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await context.DecideAsync(applicationId, x => x.Reject(), cancellationToken);
        if (result.IsSuccess)
            logger.LogEvaluation("user_decision", 0, "rejected", $"Application {applicationId}");
        return result;
    }
}
