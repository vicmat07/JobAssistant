using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Abstractions;

public interface IApplicationJobService
{
    Task<Result<Guid>> CreateJobAsync(ApplicationSubmission applicationSubmission, CancellationToken cancellationToken);
    
    Task<Result<ApplicationSubmissionDto>> GetJobAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>The newest submissions, optionally only those of one candidate or with one status.</summary>
    Task<IReadOnlyList<ApplicationSummaryDto>> ListAsync(
        Guid? candidateProfileId, SubmissionStatus? status, CancellationToken cancellationToken);

    Task<Result<ApplicationSubmissionDto>> ApproveAsync(Guid jobId, CancellationToken cancellationToken);

    Task<Result<ApplicationSubmissionDto>> RejectAsync(Guid jobId, CancellationToken cancellationToken);

    Task<Result<DocumentFile>> GetDocumentAsync(Guid jobId, DocumentType type, CancellationToken cancellationToken);
}
