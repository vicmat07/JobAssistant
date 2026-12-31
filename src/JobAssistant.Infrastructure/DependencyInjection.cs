using AgentGuard.Core.ChatClient;
using JobAssistant.Application;
using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Work;
using JobAssistant.Application.Features.JobApplications.Queries.GetDocument;
using JobAssistant.Application.Features.JobSearches.Running;
using JobAssistant.Application.Features.ProfileImports.Commands.ImportProfile;
using JobAssistant.Infrastructure.Features.JobApplications;
using JobAssistant.Infrastructure.Features.JobSearches;
using JobAssistant.Infrastructure.Features.ProfileImports;
using JobAssistant.Infrastructure.Llm;
using JobAssistant.Infrastructure.Persistence;
using JobAssistant.Infrastructure.Work;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OllamaSharp.Models;

namespace JobAssistant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OllamaOptions>(configuration.GetSection(OllamaOptions.Name));
        services.Configure<JobicyOptions>(configuration.GetSection(JobicyOptions.Name));
        services.Configure<JobSearchOptions>(configuration.GetSection(JobSearchOptions.Name));
        
        services.AddSingleton<IChatClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
            
            // HttpClient's own 100 second timeout is too short for local models;
            // AgentFrameworkStructuredLlmClient applies the configured timeout instead.
            var httpClient = new HttpClient
            {
                BaseAddress = new Uri(options.BaseUrl),
                Timeout = Timeout.InfiniteTimeSpan
            };

            // Ollama silently truncates prompts that exceed its small default context window.
            IChatClient ollamaClient = new OllamaApiClient(httpClient, options.Model);
            var chatClient = ollamaClient
                .AsBuilder()
                .ConfigureOptions(o =>
                {
                    o.AddOllamaOption(OllamaOption.NumCtx, options.ContextLength);
                    o.Temperature ??= 0.2f; // Facts matter more than variety here.
                })
                // Without the prompts and answers, unless OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT is true.
                .Use(inner => new StreamingChatClient(inner))
                .UseOpenTelemetry(sourceName: Telemetry.Name)
                .Build(sp);
            
            // No topic check: users cannot chat with the model, and it rejected job descriptions from other fields.
            var guardedClient = chatClient.UseAgentGuard(g => g
                .NormalizeInput()
                .BlockPromptInjection());
            return guardedClient;
        });
        services.AddScoped<IStructuredLlmClient, AgentFrameworkStructuredLlmClient>();
        services.AddSingleton<IDocumentRenderer, OpenXmlDocumentRenderer>();
        services.AddHttpClient<IJobSource, JobicyJobSource>((sp, client) =>
        {
            client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<JobicyOptions>>().Value.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddSingleton<IWorkQueue, WorkQueue>();
        services.AddSingleton<IDocumentTextExtractor, PdfTextExtractor>();

        services.AddDbContext<InfrastructureDbContext>(options => 
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"),
                sqlServer => sqlServer.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
        
        services.AddScoped<ApplicationDbContext>(sp => sp.GetRequiredService<InfrastructureDbContext>());
        
        return services;
    }

    public static IdentityBuilder AddUserStore(this IdentityBuilder identity) =>
        identity.AddEntityFrameworkStores<InfrastructureDbContext>();

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<InfrastructureDbContext>();
        await context.Database.MigrateAsync(cancellationToken);
    }
}