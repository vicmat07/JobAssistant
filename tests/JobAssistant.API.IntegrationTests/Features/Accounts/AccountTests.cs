using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Application.Common.Users;
using JobAssistant.Domain.Common;
using JobAssistant.Domain.JobSearches;
using JobAssistant.Domain.ProfileImports;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JobAssistant.API.IntegrationTests.Features.Accounts;

public class AccountTests(JobAssistantFactory factory) : ApiTests(factory)
{
    private readonly JobAssistantFactory _factory = factory;

    [Fact]
    public async Task Every_endpoint_needs_a_token()
    {
        var anonymous = _factory.CreateClient();
        // Taken from the routes, so that this covers new endpoints as well.
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(x => x.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .ToList();

        Assert.NotEmpty(endpoints);
        foreach (var endpoint in endpoints)
        {
            var method = endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single();
            var url = Regex.Replace(
                endpoint.RoutePattern.RawText!.Replace("{type}", "Resume"), @"\{\w+:guid\}", Guid.NewGuid().ToString());
            var response = await anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {url} returned {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Wrong_credentials_and_tokens_are_rejected()
    {
        var client = _factory.CreateClient();
        var account = new { email = $"{Guid.NewGuid():N}@example.com", password = Password };
        await client.PostAsJsonAsync("/api/account/register", account);

        var weak = await client.PostAsJsonAsync("/api/account/register", new { email = "weak@example.com", password = "short" });
        var login = await client.PostAsJsonAsync("/api/account/login", new { account.email, password = "Wrong-password-1" });
        client.DefaultRequestHeaders.Authorization = new("Bearer", "made-up");
        var madeUp = await client.GetAsync("/api/profiles");

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, madeUp.StatusCode);
    }

    [Fact]
    public async Task A_browser_logs_in_and_out_with_a_cookie()
    {
        var browser = _factory.CreateClient(); // Keeps cookies.
        var account = new { email = $"{Guid.NewGuid():N}@example.com", password = Password };
        await browser.PostAsJsonAsync("/api/account/register", account);

        var login = await browser.PostAsJsonAsync("/api/account/login?useCookies=true", account);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/profiles")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/account/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/profiles")).StatusCode);
    }

    [Fact]
    public async Task Users_only_reach_their_own_data()
    {
        _factory.Listings["private"] = [];
        var profileId = await CreateProfileAsync();
        var applicationId = await SubmitAsync(profileId, "We need a pastry chef");
        Assert.Equal("AwaitingApproval", (await WaitForApplicationAsync(applicationId)).GetProperty("status").GetString());
        var search = await Client.PostAsJsonAsync("/api/job-searches", new { candidateProfileId = profileId, query = "private" });
        var searchId = (await search.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var importId = await AddAsync(new ProfileImport("cv.pdf", "Text"), profileId);

        var other = await CreateUserClientAsync();
        (HttpMethod Method, string Url, object? Body)[] requests =
        [
            (HttpMethod.Get, $"/api/profiles/{profileId}", null),
            (HttpMethod.Put, $"/api/profiles/{profileId}", CreateProfile([new { name = "Go", proficiency = "Advanced" }])),
            (HttpMethod.Post, $"/api/profiles/{profileId}/approve", null),
            (HttpMethod.Delete, $"/api/profiles/{profileId}", null),
            (HttpMethod.Get, $"/api/profile-imports/{importId}", null),
            (HttpMethod.Get, $"/api/job-applications/{applicationId}", null),
            (HttpMethod.Post, $"/api/job-applications/{applicationId}/approve", null),
            (HttpMethod.Post, $"/api/job-applications/{applicationId}/reject", null),
            (HttpMethod.Get, $"/api/job-applications/{applicationId}/documents/FitReport", null),
            (HttpMethod.Get, $"/api/job-searches/{searchId}", null),
            (HttpMethod.Post, $"/api/job-searches/{searchId}/activate", null),
            (HttpMethod.Post, $"/api/job-searches/{searchId}/deactivate", null),
            // Using somebody else's profile.
            (HttpMethod.Post, "/api/job-applications", new { jobDescription = "C#", candidateProfileId = profileId }),
            (HttpMethod.Post, "/api/job-searches", new { query = "C#", candidateProfileId = profileId })
        ];
        foreach (var (method, url, body) in requests)
        {
            var response = await other.SendAsync(new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) });
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {url} returned {response.StatusCode}");
        }

        string[] lists =
        [
            "/api/profiles", "/api/profile-imports", "/api/job-applications", "/api/job-searches",
            $"/api/job-applications?candidateProfileId={profileId}", $"/api/job-searches?candidateProfileId={profileId}"
        ];
        foreach (var list in lists)
        {
            Assert.Equal("[]", await other.GetStringAsync(list));
            Assert.NotEqual("[]", await Client.GetStringAsync(list));
        }

        // The owner still has everything as it was.
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"/api/profile-imports/{importId}")).StatusCode);
        var profile = await Client.GetFromJsonAsync<JsonElement>($"/api/profiles/{profileId}");
        Assert.Equal("C#", profile.GetProperty("skills")[0].GetProperty("name").GetString());
        var application = await Client.GetFromJsonAsync<JsonElement>($"/api/job-applications/{applicationId}");
        Assert.Equal("AwaitingApproval", application.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Nothing_is_visible_or_saved_without_a_user()
    {
        await CreateProfileAsync();
        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Empty(await context.CandidateProfiles.ToListAsync());
        context.JobSearches.Add(new JobSearch(Guid.NewGuid(), "c#", null, 5, 24));
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public void Everything_that_can_be_queried_belongs_to_a_user()
    {
        var types = typeof(ApplicationDbContext).GetProperties()
            .Where(x => x.PropertyType.IsGenericType && x.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(x => x.PropertyType.GetGenericArguments()[0]);

        Assert.All(types, x => Assert.True(x.IsAssignableTo(typeof(OwnedEntity)), x.Name));
    }

    /// <summary>Adds an entity for the owner of the profile without going through the API.</summary>
    private async Task<Guid> AddAsync(ProfileImport import, Guid profileId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var profile = await context.CandidateProfiles.IgnoreQueryFilters().SingleAsync(x => x.Id == profileId);
        scope.ServiceProvider.GetRequiredService<CurrentUser>().ActAs(profile.OwnerId);
        context.ProfileImports.Add(import);
        await context.SaveChangesAsync();
        return import.Id;
    }
}
