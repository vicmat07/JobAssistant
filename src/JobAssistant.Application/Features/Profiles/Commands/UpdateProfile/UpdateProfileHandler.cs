using FluentValidation;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles.Commands.UpdateProfile;

/// <summary>Replaces everything in the profile except its status.</summary>
public class UpdateProfileHandler(ApplicationDbContext context, IValidator<CandidateProfile> validator)
{
    public async Task<Result<CandidateProfileDto>> HandleAsync(
        Guid profileId, CandidateProfile changes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var validation = await validator.ValidateAsync(changes, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        var profile = await context.FindProfileAsync(profileId, cancellationToken);
        if (profile is null)
            return ProfileQueries.NotFound(profileId);

        profile.ReplaceDetails(changes);
        await context.SaveChangesAsync(cancellationToken);
        return CandidateProfileDto.FromDomain(profile);
    }
}
