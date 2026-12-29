using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.JobSearches.Commands.SetJobSearchActive;

public class SetJobSearchActiveHandler(ApplicationDbContext context)
{
    public async Task<Result<JobSearchDto>> HandleAsync(
        Guid jobSearchId, bool isActive, CancellationToken cancellationToken)
    {
        var search = await context.JobSearches.SingleOrDefaultAsync(x => x.Id == jobSearchId, cancellationToken);
        if (search is null)
            return Error.NotFound($"Job search {jobSearchId} was not found.");

        if (isActive)
            search.Activate(DateTimeOffset.UtcNow);
        else
            search.Deactivate();

        await context.SaveChangesAsync(cancellationToken);
        return JobSearchDto.FromDomain(search);
    }
}
