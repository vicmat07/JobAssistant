using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Abstractions;

public interface IJobSearchService
{
    Task<Result<JobSearchDto>> CreateAsync(JobSearch jobSearch, CancellationToken cancellationToken);

    Task<IReadOnlyList<JobSearchDto>> ListAsync(Guid? candidateProfileId, CancellationToken cancellationToken);

    Task<Result<JobSearchDto>> GetAsync(Guid jobSearchId, CancellationToken cancellationToken);

    Task<Result<JobSearchDto>> SetActiveAsync(Guid jobSearchId, bool isActive, CancellationToken cancellationToken);
}
