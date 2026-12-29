using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using JobAssistant.Application.Features.ProfileImports.Commands.ImportProfile;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace JobAssistant.API.IntegrationTests.Features.ProfileImports;

public class ProfileImportTests(JobAssistantFactory factory) : ApiTests(factory)
{
    private readonly JobAssistantFactory _factory = factory;

    [Fact]
    public async Task An_imported_profile_is_corrected_and_approved_before_it_is_used()
    {
        var import = await ImportAsync();
        Assert.Contains("Kubernetes", import.GetProperty("warnings").ToString());
        var url = $"/api/profiles/{import.GetProperty("candidateProfileId").GetGuid()}";
        var profileId = import.GetProperty("candidateProfileId").GetGuid();

        var draft = (await Client.GetFromJsonAsync<JsonObject>(url))!;
        Assert.Equal("Draft", (string?)draft["status"]);
        Assert.Equal("maria.silva@example.com", (string?)draft["email"]);
        Assert.Contains(profileId.ToString(), await Client.GetStringAsync("/api/profiles?status=Draft"));

        // A draft cannot be used, and this one cannot be approved without the missing start date.
        Assert.Equal(HttpStatusCode.Conflict, (await Client.PostAsJsonAsync(
            "/api/job-applications", new { jobDescription = "C#", candidateProfileId = profileId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Client.PostAsJsonAsync(
            "/api/job-searches", new { query = "C#", candidateProfileId = profileId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.PostAsync($"{url}/approve", null)).StatusCode);

        // What GET returned can be edited and sent back.
        draft["experienceItems"]![0]!["fromDate"] = "2019-03-01";
        draft["skills"]!.AsArray().Add(new JsonObject { ["name"] = "SQL Server", ["proficiency"] = "Beginner" });
        Assert.Equal(HttpStatusCode.OK, (await Client.PutAsJsonAsync(url, draft)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.PostAsync($"{url}/approve", null)).StatusCode);

        var approved = await Client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Approved", approved.GetProperty("status").GetString());
        Assert.Equal("2019-03-01", Assert.Single(approved.GetProperty("experienceItems").EnumerateArray()).GetProperty("fromDate").GetString());
        Assert.Equal(["C#", "SQL Server"], approved.GetProperty("skills").EnumerateArray().Select(x => x.GetProperty("name").GetString()));

        var application = await WaitForApplicationAsync(await SubmitAsync(profileId, "We need a C# developer"));
        Assert.Equal("Completed", application.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Client.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task A_draft_can_be_thrown_away()
    {
        var import = await ImportAsync();
        var url = $"/api/profiles/{import.GetProperty("candidateProfileId").GetGuid()}";

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(url)).StatusCode);
        var importAfterwards = await Client.GetFromJsonAsync<JsonElement>($"/api/profile-imports/{import.GetProperty("id").GetGuid()}");
        Assert.Equal(JsonValueKind.Null, importAfterwards.GetProperty("candidateProfileId").ValueKind);
    }

    [Fact]
    public async Task Unusable_files_are_rejected()
    {
        Assert.Contains("not a PDF", await UploadInvalidAsync("Just text"u8.ToArray()));
        Assert.Contains("could not be read", await UploadInvalidAsync("%PDF-1.7 broken"u8.ToArray()));
        Assert.Contains("Scanned documents", await UploadInvalidAsync(CreatePdf([], [])));
    }

    [Fact]
    public void Columns_are_not_mixed()
    {
        var text = _factory.Services.GetRequiredService<IDocumentTextExtractor>().Extract(CreateResume()).Value!;

        // Read straight across the page, the lines of the two columns would alternate.
        var normalized = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Skills C# Azure SQL Server English", normalized);
        Assert.Contains("Engineer at Contoso Built APIs for the billing team Ran the move to the cloud", normalized);
    }

    private async Task<JsonElement> ImportAsync()
    {
        var response = await UploadAsync(CreateResume());
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var import = await WaitForAsync(response.Headers.Location!.ToString(), x => x.GetProperty("status").GetString() != "Pending");
        Assert.Equal("Completed", import.GetProperty("status").GetString());
        return import;
    }

    private async Task<string> UploadInvalidAsync(byte[] file)
    {
        var response = await UploadAsync(file);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    private Task<HttpResponseMessage> UploadAsync(byte[] file)
    {
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return Client.PostAsync("/api/profile-imports", new MultipartFormDataContent { { content, "file", "cv.pdf" } });
    }

    private static byte[] CreateResume() => CreatePdf(
        ["Skills", "C#", "Azure", "SQL Server", "English"],
        [
            "Maria Silva", "maria.silva@example.com", "Backend engineer", "Engineer at Contoso",
            "Built APIs for the billing team", "Ran the move to the cloud"
        ]);

    private static byte[] CreatePdf(string[] left, string[] right)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        for (var i = 0; i < left.Length; i++) page.AddText(left[i], 11, new PdfPoint(40, 780 - 15 * i), font);
        for (var i = 0; i < right.Length; i++) page.AddText(right[i], 11, new PdfPoint(250, 780 - 15 * i), font);
        return builder.Build();
    }
}
