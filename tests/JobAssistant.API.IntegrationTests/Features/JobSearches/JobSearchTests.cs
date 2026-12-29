using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JobAssistant.Application.Features.JobSearches.Running;

namespace JobAssistant.API.IntegrationTests.Features.JobSearches;

public class JobSearchTests(JobAssistantFactory factory) : ApiTests(factory)
{
    private readonly JobAssistantFactory _factory = factory;

    [Fact]
    public async Task Matches_wait_for_approval_and_are_offered_once()
    {
        _factory.Listings["offers"] =
        [
            Listing("1", "pastry"), Listing("2", "C#"), Listing("3", "C#"), Listing("4", "C#")
        ];
        var profileId = await CreateProfileAsync();
        var search = await CreateSearchAsync(profileId, "offers", maxResults: 2);
        await WaitForRunAsync(search, previousRun: null);

        var offers = await ListAsync(profileId, "AwaitingApproval");
        Assert.Equal(2, offers.GetArrayLength());

        // The next run skips what was offered before and finds the one that is left.
        var lastRun = (await GetSearchAsync(search)).GetProperty("lastRunAt").GetString();
        await Client.PostAsync($"/api/job-searches/{search}/activate", null);
        await WaitForRunAsync(search, lastRun);
        Assert.Equal(3, (await ListAsync(profileId, "AwaitingApproval")).GetArrayLength());
        Assert.Equal(1, (await ListAsync(profileId, "NotMatched")).GetArrayLength());

        var approved = offers[0].GetProperty("id").GetGuid();
        var rejected = offers[1].GetProperty("id").GetGuid();
        await Client.PostAsync($"/api/job-applications/{approved}/approve", null);
        await Client.PostAsync($"/api/job-applications/{rejected}/reject", null);

        Assert.Equal("Completed", (await WaitForApplicationAsync(approved)).GetProperty("status").GetString());
        Assert.Contains("Dear Hiring Manager,", await ReadDocumentAsync(approved, "CoverLetter"));
        var rejectedApplication = await WaitForApplicationAsync(rejected);
        Assert.Equal("Rejected", rejectedApplication.GetProperty("status").GetString());
        Assert.Equal(0, rejectedApplication.GetProperty("drafts").GetArrayLength());
    }

    [Fact]
    public async Task A_failing_source_is_reported_and_a_deactivated_search_stops()
    {
        var search = await CreateSearchAsync(await CreateProfileAsync(), "unknown query", maxResults: 5);

        var failed = await WaitForAsync(
            $"/api/job-searches/{search}", x => x.GetProperty("lastError").ValueKind == JsonValueKind.String);
        Assert.Equal("The job source is down.", failed.GetProperty("lastError").GetString());

        var response = await Client.PostAsync($"/api/job-searches/{search}/deactivate", null);
        Assert.False((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task The_number_of_results_is_limited()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/job-searches", new { candidateProfileId = await CreateProfileAsync(), query = "c#", maxResults = 1000 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static JobListing Listing(string id, string description) =>
        new($"test:{id}", "Developer", "Acme", "Europe", $"https://example.com/{id}", description);

    private async Task<Guid> CreateSearchAsync(Guid candidateProfileId, string query, int maxResults)
    {
        var response = await Client.PostAsJsonAsync("/api/job-searches", new { candidateProfileId, query, maxResults });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private Task<JsonElement> GetSearchAsync(Guid id) => Client.GetFromJsonAsync<JsonElement>($"/api/job-searches/{id}");

    private Task WaitForRunAsync(Guid id, string? previousRun) =>
        WaitForAsync($"/api/job-searches/{id}", x => x.GetProperty("lastRunAt").GetString() != previousRun);

    private Task<JsonElement> ListAsync(Guid profileId, string status) =>
        Client.GetFromJsonAsync<JsonElement>($"/api/job-applications?candidateProfileId={profileId}&status={status}");
}
