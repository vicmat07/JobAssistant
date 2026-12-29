using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.JobApplications;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.JobApplications.Queries.ListApplications;

/// <summary>The newest applications, optionally only those of one candidate or with one status.</summary>
public class ListApplicationsHandler(ApplicationDbContext context)
{
    public async Task<IReadOnlyList<ApplicationSummaryDto>> HandleAsync(
        Guid? candidateProfileId, SubmissionStatus? status, CancellationToken cancellationToken)
    {
        const int maxListLength = 100;

        var submissions = await context.ApplicationSubmissions
            .AsNoTracking()
            .Where(x => candidateProfileId == null || x.CandidateProfileId == candidateProfileId)
            .Where(x => status == null || x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .Take(maxListLength)
            .ToListAsync(cancellationToken);
        return [.. submissions.Select(ApplicationSummaryDto.FromDomain)];
    }
}
