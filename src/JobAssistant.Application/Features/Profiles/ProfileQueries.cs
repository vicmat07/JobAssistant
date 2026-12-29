using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.Profiles;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.Profiles;

internal static class ProfileQueries
{
    /// <summary>Returns why the profile cannot be used for applications, or null when it can.</summary>
    public static async Task<Error?> CheckProfileIsUsableAsync(
        this ApplicationDbContext context, Guid profileId, CancellationToken cancellationToken)
    {
        var status = await context.CandidateProfiles
            .Where(x => x.Id == profileId)
            .Select(x => (ProfileStatus?)x.Status)
            .SingleOrDefaultAsync(cancellationToken);

        return status switch
        {
            null => NotFound(profileId),
            ProfileStatus.Draft => Error.Conflict($"Candidate profile {profileId} is a draft. Approve it first."),
            _ => null
        };
    }

    /// <summary>Loads a profile with all of its details in order to change it.</summary>
    public static Task<CandidateProfile?> FindProfileAsync(
        this ApplicationDbContext context, Guid profileId, CancellationToken cancellationToken) =>
        context.CandidateProfiles.IncludeDetails().SingleOrDefaultAsync(x => x.Id == profileId, cancellationToken);

    public static Error NotFound(Guid profileId) => Error.NotFound($"Candidate profile {profileId} was not found.");

    public static IQueryable<CandidateProfile> IncludeDetails(this IQueryable<CandidateProfile> profiles) => profiles
        .Include(x => x.EducationItems)
        .Include(x => x.ExperienceItems)
        .Include(x => x.Languages);
}
