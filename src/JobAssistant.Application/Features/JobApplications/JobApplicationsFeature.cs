using FluentValidation;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Work;
using JobAssistant.Application.Features.JobApplications.Commands.ApproveApplication;
using JobAssistant.Application.Features.JobApplications.Commands.RejectApplication;
using JobAssistant.Application.Features.JobApplications.Commands.SubmitApplication;
using JobAssistant.Application.Features.JobApplications.Matching;
using JobAssistant.Application.Features.JobApplications.Queries.GetApplication;
using JobAssistant.Application.Features.JobApplications.Queries.GetDocument;
using JobAssistant.Application.Features.JobApplications.Queries.ListApplications;
using JobAssistant.Application.Features.JobApplications.Writing;
using JobAssistant.Domain.JobApplications;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.Application.Features.JobApplications;

internal static class JobApplicationsFeature
{
    public static IServiceCollection AddJobApplications(this IServiceCollection services) => services
        .AddScoped<SubmitApplicationHandler>()
        .AddScoped<ApproveApplicationHandler>()
        .AddScoped<RejectApplicationHandler>()
        .AddScoped<GetApplicationHandler>()
        .AddScoped<ListApplicationsHandler>()
        .AddScoped<GetDocumentHandler>()
        .AddSingleton<IValidator<ApplicationSubmission>, ApplicationSubmissionValidator>()
        .AddScoped<IWorkProcessor, ApplicationJobProcessor>()
        .AddScoped<JobMatcher>()
        .AddScoped<IAgent<AnalysisInput, AnalysisOutput>, JobAnalysisAgent>()
        .AddScoped<IAgent<MatchingInput, MatchingOutput>, RequirementMatchingAgent>()
        .AddScoped<ApplicationWriter>()
        .AddScoped<IAgent<WriterInput, WriterOutput>, ApplicationWriterAgent>()
        .AddScoped<IAgent<ReviewInput, ReviewOutput>, QualityReviewAgent>();
}
