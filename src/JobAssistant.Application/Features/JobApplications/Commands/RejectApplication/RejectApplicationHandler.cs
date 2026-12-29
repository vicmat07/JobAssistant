using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;

namespace JobAssistant.Application.Features.JobApplications.Commands.RejectApplication;

public class RejectApplicationHandler(ApplicationDbContext context)
{
    public Task<Result<ApplicationSubmissionDto>> HandleAsync(Guid applicationId, CancellationToken cancellationToken) =>
        context.DecideAsync(applicationId, x => x.Reject(), cancellationToken);
}
