using FluentValidation;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.JobSearches;

namespace JobAssistant.Application.Features.JobSearches.Commands.CreateJobSearch;

public class CreateJobSearchHandler(ApplicationDbContext context, IValidator<JobSearch> validator)
{
    public async Task<Result<JobSearchDto>> HandleAsync(JobSearch jobSearch, CancellationToken cancellationToken)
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
}
