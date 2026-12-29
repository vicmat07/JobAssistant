using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles.Commands.DeleteDraftProfile;

public class DeleteDraftProfileHandler(ApplicationDbContext context)
{
    public async Task<Result<Guid>> HandleAsync(Guid profileId, CancellationToken cancellationToken)
    {
        var profile = await context.FindProfileAsync(profileId, cancellationToken);
        if (profile is null)
            return ProfileQueries.NotFound(profileId);
        if (profile.Status != ProfileStatus.Draft)
            return Error.Conflict($"Candidate profile {profileId} is approved; only drafts can be deleted.");

        context.CandidateProfiles.Remove(profile);
        await context.SaveChangesAsync(cancellationToken);
        return profileId;
    }
}
