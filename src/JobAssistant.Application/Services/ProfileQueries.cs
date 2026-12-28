using JobAssistant.Application.Common;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Services;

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
            null => Error.NotFound($"Candidate profile {profileId} was not found."),
            ProfileStatus.Draft => Error.Conflict($"Candidate profile {profileId} is a draft. Approve it first."),
            _ => null
        };
    }

    public static IQueryable<CandidateProfile> IncludeDetails(this IQueryable<CandidateProfile> profiles) => profiles
        .Include(x => x.EducationItems)
        .Include(x => x.ExperienceItems)
        .Include(x => x.Languages);
}
