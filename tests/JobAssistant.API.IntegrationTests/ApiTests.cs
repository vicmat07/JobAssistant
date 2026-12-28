using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;

namespace JobAssistant.API.IntegrationTests;

[CollectionDefinition(nameof(ApiCollection))]
public class ApiCollection : ICollectionFixture<JobAssistantFactory>;

[Collection(nameof(ApiCollection))]
public abstract class ApiTests(JobAssistantFactory factory)
{
    protected HttpClient Client { get; } = factory.CreateClient();

    protected async Task<Guid> CreateProfileAsync()
    {
        var response = await Client.PostAsJsonAsync("/api/profiles", CreateProfile([new { name = "C#", proficiency = "Advanced" }]));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    protected static object CreateProfile(object[] skills) => new
    {
        name = "Jane Doe",
        email = "jane@example.com",
        phone = "+1 555 0100",
        location = "Lisbon",
        summary = "Engineer",
        experienceItems = new[]
        {
            new { employer = "Contoso", title = "Senior Engineer", fromDate = "2021-03-01", description = "Built APIs", technologies = new[] { "Azure" } }
        },
        languages = new[] { new { language = "English", fluency = "Native" } },
        skills
    };

    protected async Task<Guid> SubmitAsync(Guid candidateProfileId, string jobDescription)
    {
        var response = await Client.PostAsJsonAsync("/api/job-applications", new { jobDescription, candidateProfileId });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("referenceId").GetGuid();
    }

    protected Task<JsonElement> WaitForApplicationAsync(Guid id) => WaitForAsync(
        $"/api/job-applications/{id}", x => x.GetProperty("status").GetString() is not ("Pending" or "Approved"));

    protected async Task<JsonElement> WaitForAsync(string url, Func<JsonElement, bool> isDone)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var result = await Client.GetFromJsonAsync<JsonElement>(url);
            if (isDone(result))
                return result;
            await Task.Delay(100);
        }

        throw new TimeoutException($"{url} did not reach the expected state in time.");
    }

    protected async Task<string> ReadDocumentAsync(Guid applicationId, string type)
    {
        var bytes = await Client.GetByteArrayAsync($"/api/job-applications/{applicationId}/documents/{type}");
        using var document = WordprocessingDocument.Open(new MemoryStream(bytes), isEditable: false);
        Assert.Empty(new OpenXmlValidator().Validate(document));
        return document.MainDocumentPart!.Document!.InnerText;
    }
}
