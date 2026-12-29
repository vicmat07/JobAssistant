using FluentValidation;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles.Commands.CreateProfile;

public class CreateProfileHandler(ApplicationDbContext context, IValidator<CandidateProfile> validator)
{
    public async Task<Result<Guid>> HandleAsync(CandidateProfile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var validation = await validator.ValidateAsync(profile, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync(cancellationToken);
        return profile.Id;
    }
}
