using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.Profiles;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.Profiles.Queries.ListProfiles;

public class ListProfilesHandler(ApplicationDbContext context)
{
    public async Task<IReadOnlyList<ProfileSummaryDto>> HandleAsync(ProfileStatus? status, CancellationToken cancellationToken)
    {
        const int maxListLength = 100;

        return await context.CandidateProfiles
            .AsNoTracking()
            .Where(x => status == null || x.Status == status)
            .OrderBy(x => x.Name)
            .Take(maxListLength)
            .Select(x => new ProfileSummaryDto(x.Id, x.Name, x.Status))
            .ToListAsync(cancellationToken);
    }
}
