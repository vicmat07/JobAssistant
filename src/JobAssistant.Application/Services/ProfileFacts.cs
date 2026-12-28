using System.Globalization;
using JobAssistant.Application.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Services;

/// <param name="Id">What an agent cites instead of quoting, so evidence cannot be made up.</param>
internal sealed record ProfileFact(string Id, string Source, string Text);

/// <summary>
/// The profile as numbered facts. This is all the agents see of a candidate; the email address and phone number
/// are left out because no agent needs them.
/// </summary>
internal sealed class ProfileFacts
{
    private readonly Dictionary<string, ProfileFact> _byId;

    public ProfileFacts(CandidateProfileDto profile, DateOnly today)
    {
        All = [.. GetFacts(profile, today).Select((x, index) => new ProfileFact($"F{index + 1}", x.Source, x.Text))];
        _byId = All.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<ProfileFact> All { get; }

    /// <summary>Resolves cited ids; ids that do not exist are ignored.</summary>
    public IReadOnlyList<Evidence> Resolve(IEnumerable<string> factIds) =>
    [
        .. factIds
            .Select(x => _byId.GetValueOrDefault(x.Trim()))
            .OfType<ProfileFact>()
            .Distinct()
            .Select(x => new Evidence(x.Source, x.Text))
    ];

    public static string FormatPeriod(DateOnly? from, DateOnly? to, string? openEnd = null)
    {
        string?[] parts = [Format(from), Format(to) ?? openEnd];
        return string.Join(" – ", parts.OfType<string>());

        static string? Format(DateOnly? date) => date?.ToString("MMM yyyy", CultureInfo.InvariantCulture);
    }

    public static string FormatEducation(EducationDto education)
    {
        var period = FormatPeriod(education.FromDate, education.ToDate);
        var text = $"{education.Description}, {education.Institution}";
        return period.Length > 0 ? $"{text} ({period})" : text;
    }

    private static IEnumerable<(string Source, string Text)> GetFacts(CandidateProfileDto profile, DateOnly today)
    {
        if (!string.IsNullOrWhiteSpace(profile.Summary))
            yield return ("Summary", profile.Summary);

        if (!string.IsNullOrWhiteSpace(profile.Location))
            yield return ("Location", profile.Location);

        foreach (var item in profile.ExperienceItems)
        {
            var source = $"Experience: {item.Title}, {item.Employer}";
            // Models are bad at date arithmetic, so the duration is spelled out.
            var period = $"{FormatPeriod(item.FromDate, item.ToDate, "Present")} ({FormatDuration(item.FromDate, item.ToDate ?? today)})";
            yield return (source, $"{item.Title} at {item.Employer}, {period}");
            yield return (source, item.Description);
            if (item.Technologies.Count > 0)
                yield return (source, $"Technologies used at {item.Employer}: {string.Join(", ", item.Technologies)}");
        }

        foreach (var item in profile.EducationItems)
            yield return ("Education", FormatEducation(item));

        foreach (var item in profile.Skills)
            yield return ("Skills", $"{item.Name} ({item.Proficiency})");

        foreach (var item in profile.Languages)
            yield return ("Languages", $"{item.Language} ({item.Fluency})");
    }

    private static string FormatDuration(DateOnly from, DateOnly to)
    {
        var months = Math.Max(1, (to.Year - from.Year) * 12 + to.Month - from.Month);
        return (months / 12, months % 12) switch
        {
            (0, var m) => Plural(m, "month"),
            (var y, 0) => Plural(y, "year"),
            var (y, m) => $"{Plural(y, "year")} {Plural(m, "month")}"
        };

        static string Plural(int count, string unit) => $"{count} {unit}{(count == 1 ? "" : "s")}";
    }
}
