using FluentValidation;
using JobAssistant.Application.Features.JobSearches.Commands.CreateJobSearch;
using JobAssistant.Application.Features.JobSearches.Commands.SetJobSearchActive;
using JobAssistant.Application.Features.JobSearches.Queries.GetJobSearch;
using JobAssistant.Application.Features.JobSearches.Queries.ListJobSearches;
using JobAssistant.Application.Features.JobSearches.Running;
using JobAssistant.Domain.JobSearches;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.Application.Features.JobSearches;

internal static class JobSearchesFeature
{
    public static IServiceCollection AddJobSearches(this IServiceCollection services) => services
        .AddScoped<CreateJobSearchHandler>()
        .AddScoped<SetJobSearchActiveHandler>()
        .AddScoped<GetJobSearchHandler>()
        .AddScoped<ListJobSearchesHandler>()
        .AddSingleton<IValidator<JobSearch>, JobSearchValidator>()
        .AddScoped<IJobSearchRunner, JobSearchRunner>();
}
