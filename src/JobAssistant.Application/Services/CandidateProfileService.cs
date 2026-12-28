using FluentValidation;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Services;

internal class CandidateProfileService(
    ApplicationDbContext context,
    IValidator<CandidateProfile> validator) : ICandidateProfileService
{
    private const int MaxListLength = 100;

    public async Task<Result<Guid>> CreateProfileAsync(CandidateProfile candidateProfile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidateProfile);

        var validation = await validator.ValidateAsync(candidateProfile, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());
        
        context.CandidateProfiles.Add(candidateProfile);
        await context.SaveChangesAsync(cancellationToken);
        
        return candidateProfile.Id;
    }

    public async Task<Result<CandidateProfileDto>> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        var profile = await context.CandidateProfiles
            .AsNoTracking()
            .IncludeDetails()
            .SingleOrDefaultAsync(x => x.Id == candidateProfileId, cancellationToken);

        return profile is null ? NotFound(candidateProfileId) : CandidateProfileDto.FromDomain(profile);
    }

    public async Task<IReadOnlyList<ProfileSummaryDto>> ListAsync(ProfileStatus? status, CancellationToken cancellationToken = default) =>
        await context.CandidateProfiles
            .AsNoTracking()
            .Where(x => status == null || x.Status == status)
            .OrderBy(x => x.Name)
            .Take(MaxListLength)
            .Select(x => new ProfileSummaryDto(x.Id, x.Name, x.Status))
            .ToListAsync(cancellationToken);

    public async Task<Result<CandidateProfileDto>> UpdateAsync(
        Guid candidateProfileId, CandidateProfile changes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var validation = await validator.ValidateAsync(changes, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        var profile = await FindTrackedAsync(candidateProfileId, cancellationToken);
        if (profile is null)
            return NotFound(candidateProfileId);

        profile.ReplaceDetails(changes);
        await context.SaveChangesAsync(cancellationToken);
        return CandidateProfileDto.FromDomain(profile);
    }

    public async Task<Result<CandidateProfileDto>> ApproveAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        var profile = await FindTrackedAsync(candidateProfileId, cancellationToken);
        if (profile is null)
            return NotFound(candidateProfileId);
        if (profile.Status != ProfileStatus.Draft)
            return Error.Conflict($"Candidate profile {candidateProfileId} is already approved.");

        // An imported draft can be incomplete; it has to be corrected before it can be approved.
        var validation = await validator.ValidateAsync(profile, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        profile.Approve();
        await context.SaveChangesAsync(cancellationToken);
        return CandidateProfileDto.FromDomain(profile);
    }

    public async Task<Result<Guid>> DeleteDraftAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        var profile = await FindTrackedAsync(candidateProfileId, cancellationToken);
        if (profile is null)
            return NotFound(candidateProfileId);
        if (profile.Status != ProfileStatus.Draft)
            return Error.Conflict($"Candidate profile {candidateProfileId} is approved; only drafts can be deleted.");

        context.CandidateProfiles.Remove(profile);
        await context.SaveChangesAsync(cancellationToken);
        return candidateProfileId;
    }

    private Task<CandidateProfile?> FindTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        context.CandidateProfiles.IncludeDetails().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    private static Error NotFound(Guid id) => Error.NotFound($"Candidate profile {id} was not found.");
}
