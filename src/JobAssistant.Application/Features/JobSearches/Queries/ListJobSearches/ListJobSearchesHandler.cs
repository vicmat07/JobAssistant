using JobAssistant.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.JobSearches.Queries.ListJobSearches;

public class ListJobSearchesHandler(ApplicationDbContext context)
{
    public async Task<IReadOnlyList<JobSearchDto>> HandleAsync(Guid? candidateProfileId, CancellationToken cancellationToken)
    {
        var searches = await context.JobSearches
            .AsNoTracking()
            .Where(x => candidateProfileId == null || x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return [.. searches.Select(JobSearchDto.FromDomain)];
    }
}
