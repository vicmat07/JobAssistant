using FluentValidation;
using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Agents;
using JobAssistant.Application.Services;
using JobAssistant.Application.Validators;
using JobAssistant.Domain.Models;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services
            .AddScoped<IAgent<AnalysisInput, AnalysisOutput>, JobAnalysisAgent>()
            .AddScoped<IAgent<MatchingInput, MatchingOutput>, RequirementMatchingAgent>()
            .AddScoped<IAgent<WriterInput, WriterOutput>, ApplicationWriterAgent>()
            .AddScoped<IAgent<ReviewInput, ReviewOutput>, QualityReviewAgent>()
            .AddScoped<IAgent<ExtractionInput, ExtractionOutput>, ProfileExtractionAgent>()
            .AddScoped<JobMatcher>()
            .AddScoped<ApplicationWriter>()
            .AddScoped<IWorkProcessor, ApplicationJobProcessor>()
            .AddScoped<IWorkProcessor, ProfileImportProcessor>()
            .AddScoped<IProfileImportService, ProfileImportService>()
            .AddScoped<IApplicationJobService, ApplicationJobService>()
            .AddScoped<IJobSearchService, JobSearchService>()
            .AddScoped<IJobSearchRunner, JobSearchRunner>()
            .AddScoped<ICandidateProfileService, CandidateProfileService>()
            .AddSingleton<IValidator<CandidateProfile>, CandidateProfileValidator>()
            .AddSingleton<IValidator<ApplicationSubmission>, ApplicationSubmissionValidator>()
            .AddSingleton<IValidator<JobSearch>, JobSearchValidator>();
    }
}
