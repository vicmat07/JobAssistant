using JobAssistant.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Features.ProfileImports.Queries.ListProfileImports;

/// <summary>The newest imports, including those that are still running or have failed.</summary>
public class ListProfileImportsHandler(ApplicationDbContext context)
{
    public async Task<IReadOnlyList<ProfileImportDto>> HandleAsync(CancellationToken cancellationToken)
    {
        const int maxListLength = 100;

        var imports = await context.ProfileImports
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(maxListLength)
            .ToListAsync(cancellationToken);
        return [.. imports.Select(ProfileImportDto.FromDomain)];
    }
}
