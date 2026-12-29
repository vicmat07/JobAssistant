using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.API.IntegrationTests.Features.JobApplications;

public class JobApplicationTests(JobAssistantFactory factory) : ApiTests(factory)
{
    [Fact]
    public async Task A_matching_job_produces_a_report_a_resume_and_a_cover_letter()
    {
        var id = await SubmitAsync(await CreateProfileAsync(), "We need a C# developer");

        var application = await WaitForApplicationAsync(id);

        Assert.Equal("Completed", application.GetProperty("status").GetString());
        var report = application.GetProperty("fitReport");
        Assert.Equal(100, report.GetProperty("fitScore").GetInt32());
        Assert.Equal("Engineer", report.GetProperty("requirements")[0].GetProperty("evidence")[0].GetProperty("text").GetString());
        var draft = application.GetProperty("drafts")[0];
        Assert.Equal("Approved", draft.GetProperty("status").GetString());
        Assert.Equal("I am applying.", draft.GetProperty("coverLetter").GetProperty("opening").GetString());

        Assert.Contains("Met: C# (3 of 3 points)", await ReadDocumentAsync(id, "FitReport"));
        var resume = await ReadDocumentAsync(id, "Resume");
        Assert.Contains("jane@example.com | +1 555 0100 | Lisbon", resume);
        Assert.Contains("Senior Engineer | Contoso | Mar 2021 – Present", resume);
        Assert.Contains("Application for Backend Developer at Acme", await ReadDocumentAsync(id, "CoverLetter"));
    }

    [Fact]
    public async Task A_poor_fit_only_continues_after_approval()
    {
        var id = await SubmitAsync(await CreateProfileAsync(), "We need a pastry chef");

        var application = await WaitForApplicationAsync(id);
        Assert.Equal("AwaitingApproval", application.GetProperty("status").GetString());
        Assert.Contains("Missing: Pastry", await ReadDocumentAsync(id, "FitReport"));
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/job-applications/{id}/documents/Resume")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Client.PostAsync($"/api/job-applications/{id}/approve", null)).StatusCode);

        application = await WaitForApplicationAsync(id);
        Assert.Equal("Completed", application.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Client.PostAsync($"/api/job-applications/{id}/reject", null)).StatusCode);
    }

    [Fact]
    public async Task Jobs_are_processed_at_the_same_time()
    {
        var profileId = await CreateProfileAsync();

        var first = await SubmitAsync(profileId, "rendezvous 1");
        var second = await SubmitAsync(profileId, "rendezvous 2");

        Assert.Equal("Completed", (await WaitForApplicationAsync(first)).GetProperty("status").GetString());
        Assert.Equal("Completed", (await WaitForApplicationAsync(second)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_failing_model_fails_the_job_but_not_the_next_one()
    {
        var profileId = await CreateProfileAsync();

        var failed = await WaitForApplicationAsync(await SubmitAsync(profileId, "unreachable"));
        var succeeded = await WaitForApplicationAsync(await SubmitAsync(profileId, "We need a C# developer"));

        Assert.Equal("Failed", failed.GetProperty("status").GetString());
        Assert.Equal("The model could not be reached.", failed.GetProperty("error").GetString());
        Assert.Equal("Completed", succeeded.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Created_profile_can_be_read_back()
    {
        var profile = await Client.GetFromJsonAsync<JsonElement>($"/api/profiles/{await CreateProfileAsync()}");

        Assert.Equal("jane@example.com", profile.GetProperty("email").GetString());
        Assert.Equal("Azure", profile.GetProperty("experienceItems")[0].GetProperty("technologies")[0].GetString());
        Assert.Equal("Advanced", profile.GetProperty("skills")[0].GetProperty("proficiency").GetString());
        Assert.Equal("Native", profile.GetProperty("languages")[0].GetProperty("fluency").GetString());
    }

    [Fact]
    public async Task Invalid_requests_return_problem_details()
    {
        var noSkills = await Client.PostAsJsonAsync("/api/profiles", CreateProfile([]));
        var unknownProfile = await Client.PostAsJsonAsync(
            "/api/job-applications", new { jobDescription = "C#", candidateProfileId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, noSkills.StatusCode);
        Assert.True((await noSkills.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Skills", out _));
        Assert.Equal(HttpStatusCode.NotFound, unknownProfile.StatusCode);
        Assert.Equal("application/problem+json", unknownProfile.Content.Headers.ContentType?.MediaType);
    }
}
