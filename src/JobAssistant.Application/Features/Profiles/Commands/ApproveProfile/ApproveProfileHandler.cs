using FluentValidation;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles.Commands.ApproveProfile;

public class ApproveProfileHandler(ApplicationDbContext context, IValidator<CandidateProfile> validator)
{
    public async Task<Result<CandidateProfileDto>> HandleAsync(Guid profileId, CancellationToken cancellationToken)
    {
        var profile = await context.FindProfileAsync(profileId, cancellationToken);
        if (profile is null)
            return ProfileQueries.NotFound(profileId);
        if (profile.Status != ProfileStatus.Draft)
            return Error.Conflict($"Candidate profile {profileId} is already approved.");

        // An imported draft can be incomplete; it has to be corrected before it can be approved.
        var validation = await validator.ValidateAsync(profile, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        profile.Approve();
        await context.SaveChangesAsync(cancellationToken);
        return CandidateProfileDto.FromDomain(profile);
    }
}
