using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;

namespace JobAssistant.Application.Features.JobApplications.Queries.GetApplication;

public class GetApplicationHandler(ApplicationDbContext context)
{
    public async Task<Result<ApplicationSubmissionDto>> HandleAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var submission = await context.FindApplicationAsync(applicationId, cancellationToken);
        return submission is null ? ApplicationQueries.NotFound(applicationId) : ApplicationSubmissionDto.FromDomain(submission);
    }
}
