using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.JobSearches.Queries.GetJobSearch;

public class GetJobSearchHandler(ApplicationDbContext context)
{
    public async Task<Result<JobSearchDto>> HandleAsync(Guid jobSearchId, CancellationToken cancellationToken)
    {
        var search = await context.JobSearches.AsNoTracking().SingleOrDefaultAsync(x => x.Id == jobSearchId, cancellationToken);
        return search is null
            ? Error.NotFound($"Job search {jobSearchId} was not found.")
            : JobSearchDto.FromDomain(search);
    }
}
