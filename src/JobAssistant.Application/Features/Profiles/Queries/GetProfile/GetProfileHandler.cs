using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.Profiles.Queries.GetProfile;

public class GetProfileHandler(ApplicationDbContext context)
{
    public async Task<Result<CandidateProfileDto>> HandleAsync(Guid profileId, CancellationToken cancellationToken)
    {
        var profile = await context.CandidateProfiles
            .AsNoTracking()
            .IncludeDetails()
            .SingleOrDefaultAsync(x => x.Id == profileId, cancellationToken);

        return profile is null ? ProfileQueries.NotFound(profileId) : CandidateProfileDto.FromDomain(profile);
    }
}
