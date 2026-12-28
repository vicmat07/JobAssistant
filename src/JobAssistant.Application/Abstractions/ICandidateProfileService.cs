using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Abstractions;

public interface ICandidateProfileService
{
    Task<Result<Guid>> CreateProfileAsync(CandidateProfile candidateProfile, CancellationToken cancellationToken = default);
    
    Task<Result<CandidateProfileDto>> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProfileSummaryDto>> ListAsync(ProfileStatus? status, CancellationToken cancellationToken = default);

    /// <summary>Replaces everything in the profile except its status.</summary>
    Task<Result<CandidateProfileDto>> UpdateAsync(
        Guid candidateProfileId, CandidateProfile changes, CancellationToken cancellationToken = default);

    Task<Result<CandidateProfileDto>> ApproveAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);

    Task<Result<Guid>> DeleteDraftAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
}
