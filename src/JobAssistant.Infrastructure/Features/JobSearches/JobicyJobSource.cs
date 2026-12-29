using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using JobAssistant.Application.Common;
using JobAssistant.Application.Features.JobSearches.Running;

namespace JobAssistant.Infrastructure.Features.JobSearches;

/// <summary>
/// Remote jobs published in the last seven days, from https://jobi.cy/apidocs. Its terms ask to credit Jobicy
/// and link to the listing, so the listing URL must stay visible wherever a job is shown.
/// </summary>
internal partial class JobicyJobSource(HttpClient httpClient) : IJobSource
{
    private const int MaxListings = 100;

    public async Task<IReadOnlyList<JobListing>> SearchAsync(string query, string? region, CancellationToken cancellationToken)
    {
        var url = $"api/jobs?count={MaxListings}&tag={Uri.EscapeDataString(query)}";
        if (!string.IsNullOrWhiteSpace(region))
            url += $"&geo={Uri.EscapeDataString(region)}";

        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken);
                throw new JobSourceException($"Jobicy rejected the search: {error?.Error ?? "unknown reason"}");
            }

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<JobsResponse>(cancellationToken);
            return
            [
                .. (result?.Jobs ?? []).Select(x => new JobListing(
                    $"jobicy:{x.Id}",
                    WebUtility.HtmlDecode(x.JobTitle),
                    WebUtility.HtmlDecode(x.CompanyName),
                    WebUtility.HtmlDecode(x.JobGeo),
                    x.Url,
                    ToPlainText(x.JobDescription ?? "")))
            ];
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
                                   || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new JobSourceException("Jobicy could not be reached or returned an unexpected response.", ex);
        }
    }

    internal static string ToPlainText(string html)
    {
        var text = BlockEndRegex().Replace(html, "\n");
        text = WebUtility.HtmlDecode(TagRegex().Replace(text, ""));
        return string.Join('\n', text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    [GeneratedRegex(@"<br\s*/?>|</(p|div|li|ul|ol|h[1-6]|tr)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEndRegex();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagRegex();

    private sealed record JobsResponse(IReadOnlyList<Job>? Jobs);

    private sealed record Job(
        long Id, string JobTitle, string? CompanyName, string? JobGeo, string? Url, string? JobDescription);

    private sealed record ErrorResponse(string? Error);
}
