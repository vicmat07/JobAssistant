using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.ProfileImports.Queries.GetProfileImport;

public class GetProfileImportHandler(ApplicationDbContext context)
{
    public async Task<Result<ProfileImportDto>> HandleAsync(Guid importId, CancellationToken cancellationToken)
    {
        var import = await context.ProfileImports.AsNoTracking().SingleOrDefaultAsync(x => x.Id == importId, cancellationToken);
        return import is null
            ? Error.NotFound($"Profile import {importId} was not found.")
            : ProfileImportDto.FromDomain(import);
    }
}
