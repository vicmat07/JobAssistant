using FluentValidation;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Common;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace JobAssistant.Application.Services;

internal class JobSearchService(ApplicationDbContext context, IValidator<JobSearch> validator) : IJobSearchService
{
    public async Task<Result<JobSearchDto>> CreateAsync(JobSearch jobSearch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jobSearch);

        var validation = await validator.ValidateAsync(jobSearch, cancellationToken);
        if (!validation.IsValid)
            return Error.Validation(validation.ToDictionary());

        if (await context.CheckProfileIsUsableAsync(jobSearch.CandidateProfileId, cancellationToken) is { } error)
            return error;

        context.JobSearches.Add(jobSearch);
        await context.SaveChangesAsync(cancellationToken);
        return JobSearchDto.FromDomain(jobSearch);
    }

    public async Task<IReadOnlyList<JobSearchDto>> ListAsync(Guid? candidateProfileId, CancellationToken cancellationToken)
    {
        var searches = await context.JobSearches
            .AsNoTracking()
            .Where(x => candidateProfileId == null || x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return [.. searches.Select(JobSearchDto.FromDomain)];
    }

    public async Task<Result<JobSearchDto>> GetAsync(Guid jobSearchId, CancellationToken cancellationToken)
    {
        var search = await context.JobSearches.AsNoTracking().SingleOrDefaultAsync(x => x.Id == jobSearchId, cancellationToken);
        return search is null ? NotFound(jobSearchId) : JobSearchDto.FromDomain(search);
    }

    public async Task<Result<JobSearchDto>> SetActiveAsync(Guid jobSearchId, bool isActive, CancellationToken cancellationToken)
    {
        var search = await context.JobSearches.SingleOrDefaultAsync(x => x.Id == jobSearchId, cancellationToken);
        if (search is null)
            return NotFound(jobSearchId);

        if (isActive)
            search.Activate(DateTimeOffset.UtcNow);
        else
            search.Deactivate();

        await context.SaveChangesAsync(cancellationToken);
        return JobSearchDto.FromDomain(search);
    }

    private static Error NotFound(Guid jobSearchId) => Error.NotFound($"Job search {jobSearchId} was not found.");
}
