using JobAssistant.Application.Abstractions;
using JobAssistant.Application.Services;
using JobAssistant.Domain.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.API.IntegrationTests;

[Collection(nameof(ApiCollection))]
public class MigrationTests(JobAssistantFactory factory)
{
    [Fact]
    public async Task Older_data_is_converted()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // A separate database, so the one the API is using keeps its schema.
        context.Database.SetConnectionString(
            new SqlConnectionStringBuilder(factory.ConnectionString) { InitialCatalog = "MigrationTests" }.ConnectionString);

        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("InitialMigration");
        var id = Guid.NewGuid();
        await context.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO CandidateProfiles (Id, Name, Summary, ExperienceItems, Languages, Skills) VALUES ({id}, 'Jane', 'Engineer',
             {"""[{"Employer":"Contoso","Title":"Engineer","FromDate":"2019-01-01T18:49:00Z","ToDate":null,"Description":"Built APIs","Technologies":["C#","Azure"]}]"""},
             {"""[{"Language":"English","Fluency":"fluent"}]"""},
             {"""["C#","SQL"]"""})
             """);
        // An application as it was stored before reports and letters were structured.
        await migrator.MigrateAsync("CandidateContactDetails");
        var submissionId = Guid.NewGuid();
        await context.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO ApplicationSubmissions (Id, CandidateProfileId, Status, CreatedAt, JobInformation, MatchAssessment)
             VALUES ({submissionId}, {id}, 'Completed', SYSDATETIMEOFFSET(),
             {"""{"Title":"Developer","Company":"Acme","Description":"We need C#","Requirements":[{"Description":"C#","RequirementType":"Optional"}]}"""},
             {"""{"FitScore":80,"Recommendation":"strong fit","RequirementMatches":[{"SkillName":"C#","Evidence":"Uses \"C#\"","MatchType":"Match"},{"SkillName":"Go","Evidence":"","MatchType":"Missing"}],"CreatedAt":"2026-12-28T20:09:34.4343069+00:00"}"""});
             INSERT INTO ApplicationDrafts (Id, ApplicationSubmissionId, Status, CreatedAt, CoverLetter, Resume, ValidationReport)
             VALUES (NEWID(), {submissionId}, 'Approved', SYSDATETIMEOFFSET(), {"Dear Hiring Manager,\n\nHello.\n\nJane"},
             {"""{"CandidateName":"Jane","Headline":"Engineer","ProfessionalSummary":"","CoreSkills":[],"Experience":[],"Education":[],"Languages":[]}"""},
             {"""{"Passed":true,"ClaimChecks":[],"Issues":[]}"""});
             """);
        await migrator.MigrateAsync();

        var result = await scope.ServiceProvider.GetRequiredService<ICandidateProfileService>().GetByIdAsync(id);

        Assert.True(result.IsSuccess);
        Assert.Equal(ProfileStatus.Approved, result.Value.Status);
        var experience = Assert.Single(result.Value.ExperienceItems);
        Assert.Equal(new DateOnly(2019, 1, 1), experience.FromDate);
        Assert.Null(experience.ToDate);
        Assert.Equal(["C#", "Azure"], experience.Technologies);
        Assert.Equal(LanguageProficiency.Advanced, Assert.Single(result.Value.Languages).Fluency);
        Assert.Equal(["C#", "SQL"], result.Value.Skills.Select(x => x.Name));

        var application = await scope.ServiceProvider.GetRequiredService<IApplicationJobService>().GetJobAsync(submissionId, default);

        Assert.True(application.IsSuccess);
        Assert.Equal(80, application.Value.FitReport?.FitScore);
        Assert.Equal(FitRecommendation.Strong, application.Value.FitReport?.Recommendation);
        Assert.Equal(
            [("C#", RequirementType.Optional, RequirementVerdict.Met, 1), ("Go", RequirementType.Required, RequirementVerdict.Missing, 0)],
            application.Value.FitReport!.Requirements.Select(x => (x.Requirement, x.Type, x.Verdict, x.Evidence.Count)));
        Assert.Equal("Dear Hiring Manager,\n\nHello.\n\nJane", Assert.Single(application.Value.Drafts).CoverLetter.Opening);
    }
}
