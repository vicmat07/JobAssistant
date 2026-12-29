using System.Net;
using JobAssistant.Application.Features.JobSearches.Running;
using JobAssistant.Infrastructure.Features.JobSearches;

namespace JobAssistant.API.IntegrationTests.Features.JobSearches;

public class JobicyJobSourceTests
{
    [Fact]
    public async Task Listings_are_converted_to_plain_text()
    {
        Uri? requested = null;
        var source = CreateSource(HttpStatusCode.OK, """
            {"jobs":[{"id":7,"jobTitle":"R&amp;D Engineer","companyName":"Acme","jobGeo":"Europe","url":"https://jobicy.com/jobs/7",
            "jobDescription":"<p>Uses <b>C#</b> &amp; SQL</p><ul><li>Azure</li></ul>"}]}
            """, x => requested = x);

        var listing = Assert.Single(await source.SearchAsync("c# .net", "europe", CancellationToken.None));

        Assert.Equal("https://jobicy.com/api/jobs?count=100&tag=c%23%20.net&geo=europe", requested?.AbsoluteUri);
        Assert.Equal(("jobicy:7", "R&D Engineer", "Uses C# & SQL\nAzure"), (listing.SourceId, listing.Title, listing.Description));
    }

    [Fact]
    public async Task An_invalid_region_is_explained()
    {
        var source = CreateSource(HttpStatusCode.BadRequest, """{"success":false,"error":"Invalid 'geo' value."}""");

        var exception = await Assert.ThrowsAsync<JobSourceException>(
            () => source.SearchAsync("c#", "atlantis", CancellationToken.None));

        Assert.Contains("Invalid 'geo' value.", exception.Message);
    }

    private static JobicyJobSource CreateSource(HttpStatusCode status, string json, Action<Uri?>? onRequest = null) =>
        new(new HttpClient(new StubHandler(status, json, onRequest)) { BaseAddress = new Uri("https://jobicy.com") });

    private class StubHandler(HttpStatusCode status, string json, Action<Uri?>? onRequest) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            onRequest?.Invoke(request.RequestUri);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}
