using System.Collections.Concurrent;
using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.JobApplications.Matching;
using JobAssistant.Application.Features.JobApplications.Writing;
using JobAssistant.Application.Features.JobSearches.Running;
using JobAssistant.Application.Features.ProfileImports.Extraction;
using JobAssistant.Domain.JobApplications;
using JobAssistant.Domain.JobSearches;
using JobAssistant.Domain.Profiles;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace JobAssistant.API.IntegrationTests;

/// <summary>Runs the API against a real SQL Server, a scripted model and a scripted job source.</summary>
public class JobAssistantFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ConnectionString => _database.GetConnectionString();

    /// <summary>What the job source returns for a query.</summary>
    public ConcurrentDictionary<string, IReadOnlyList<JobListing>> Listings { get; } = new();

    public Task InitializeAsync() => _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("JobSearch:PollIntervalSeconds", "1");
        builder.ConfigureTestServices(services => services
            .AddSingleton<IStructuredLlmClient, ScriptedLlmClient>()
            .AddSingleton<IJobSource>(new ScriptedJobSource(Listings)));
    }

    private class ScriptedJobSource(ConcurrentDictionary<string, IReadOnlyList<JobListing>> listings) : IJobSource
    {
        public Task<IReadOnlyList<JobListing>> SearchAsync(string query, string? region, CancellationToken cancellationToken) =>
            Task.FromResult(listings.TryGetValue(query, out var result)
                ? result
                : throw new JobSourceException("The job source is down."));
    }

    /// <summary>The job description decides what happens.</summary>
    private class ScriptedLlmClient : IStructuredLlmClient
    {
        private readonly TaskCompletionSource _twoJobsRunning = new();
        private int _waitingJobs;

        public async Task<TOutput> ExecuteAsync<TOutput>(string systemPrompt, object input, CancellationToken cancellationToken = default)
            where TOutput : class
        {
            object output = input switch
            {
                AnalysisInput x => await AnalyzeAsync(x.JobDescription),
                ExtractionInput => new ExtractionOutput(
                    "Maria Silva", "Backend engineer", null,
                    [new ExtractedExperience("Contoso", "Engineer", null, null, "Built APIs", ["Azure", "Kubernetes"])],
                    [], [new ExtractedSkill("C#", SkillProficiency.Advanced)], []),
                MatchingInput x => new MatchingOutput([.. x.Requirements.Select(r => new RequirementResult(
                    r.Id, ["F1"], "Because", r.Description == "Pastry" ? RequirementVerdict.Missing : RequirementVerdict.Met))]),
                WriterInput => new WriterOutput(
                    "Engineer", "Summary", ["C#"], [new WrittenExperience(0, ["Built APIs"])], "I am applying.", ["I know C#."], "Bye."),
                ReviewInput x => new ReviewOutput(
                    [.. x.Statements.Select(s => new ReviewResult(s.Id, [new ReviewedClaim(s.Text, ClaimKind.Background, ["F1"], true)]))]),
                _ => throw new NotSupportedException(input.GetType().Name)
            };
            return (TOutput)output;
        }

        private async Task<AnalysisOutput> AnalyzeAsync(string description)
        {
            if (description.Contains("unreachable"))
                throw new LlmUnavailableException("The model could not be reached.");

            if (description.Contains("rendezvous"))
            {
                // Only continues once two jobs are being processed at the same time.
                if (Interlocked.Increment(ref _waitingJobs) == 2)
                    _twoJobsRunning.SetResult();
                await _twoJobsRunning.Task.WaitAsync(TimeSpan.FromSeconds(8));
            }

            return new AnalysisOutput(
                "Backend Developer", "Acme", null,
                [new JobRequirement(description.Contains("pastry") ? "Pastry" : "C#", RequirementType.Required)]);
        }
    }
}
