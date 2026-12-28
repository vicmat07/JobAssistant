using JobAssistant.Application.Common;
using JobAssistant.Application.Models;

namespace JobAssistant.Application.Abstractions;

public interface IProfileImportService
{
    Task<Result<ProfileImportDto>> CreateAsync(string fileName, byte[] document, CancellationToken cancellationToken);

    Task<Result<ProfileImportDto>> GetAsync(Guid importId, CancellationToken cancellationToken);
}
