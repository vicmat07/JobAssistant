using FluentValidation;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Work;
using JobAssistant.Application.Features.ProfileImports.Commands.ImportProfile;
using JobAssistant.Application.Features.ProfileImports.Extraction;
using JobAssistant.Application.Features.ProfileImports.Queries.GetProfileImport;
using JobAssistant.Application.Features.ProfileImports.Queries.ListProfileImports;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.Application.Features.ProfileImports;

internal static class ProfileImportsFeature
{
    public static IServiceCollection AddProfileImports(this IServiceCollection services) => services
        .AddScoped<ImportProfileHandler>()
        .AddScoped<GetProfileImportHandler>()
        .AddScoped<ListProfileImportsHandler>()
        .AddScoped<IWorkProcessor, ProfileImportProcessor>()
        .AddScoped<IAgent<ExtractionInput, ExtractionOutput>, ProfileExtractionAgent>();
}
