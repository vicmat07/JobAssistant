using System.Globalization;
using System.Text.RegularExpressions;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.ProfileImports.Extraction;

/// <summary>
/// Builds a draft profile from what the model extracted and compares it with the document: invented skills are
/// dropped, and everything else a person should look at becomes a warning.
/// </summary>
internal sealed partial class ProfileDraftBuilder(string documentText)
{
    private readonly string _document = Normalize(documentText);
    private readonly List<string> _warnings = [];

    public IReadOnlyList<string> Warnings => _warnings;

    /// <summary>How many of the extracted names, titles, skills and so on were looked up in the document.</summary>
    public int CheckedValues { get; private set; }

    public int FoundValues { get; private set; }

    public CandidateProfile Build(ExtractionOutput output, string? email, string? phone)
    {
        var experience = output.Experience.Select(BuildExperience).ToList();
        var education = output.Education.Select(BuildEducation).ToList();
        var skills = BuildSkills(output.Skills);
        var languages = BuildLanguages(output.Languages);

        if (string.IsNullOrWhiteSpace(output.Name)) _warnings.Add("No name was found.");
        WarnIfNotInDocument("name", output.Name);
        WarnIfNotInDocument("location", output.Location);
        if (email is null) _warnings.Add("No email address was found.");
        if (phone is null) _warnings.Add("No phone number was found.");
        if (experience.Count == 0) _warnings.Add("No work experience was found.");
        if (skills.Count == 0) _warnings.Add("No skills were found.");

        return new CandidateProfile(
            Guid.NewGuid(),
            Limit(output.Name, CandidateProfileValidator.MaxNameLength),
            output.Summary?.Trim() ?? "",
            experience,
            languages,
            education,
            skills,
            email is { Length: <= CandidateProfileValidator.MaxEmailLength } ? email : null,
            phone,
            string.IsNullOrWhiteSpace(output.Location) ? null : Limit(output.Location, CandidateProfileValidator.MaxNameLength),
            ProfileStatus.Draft);
    }

    private ExperienceItem BuildExperience(ExtractedExperience item)
    {
        var label = $"{item.Title ?? "unknown title"} at {item.Employer ?? "unknown employer"}";
        WarnIfNotInDocument("employer", item.Employer);
        WarnIfNotInDocument("job title", item.Title);

        var from = ParseDate(item.FromDate);
        var to = ParseDate(item.ToDate);
        WarnAboutMissingMonth(label, item.FromDate, item.ToDate);
        if (from is null) _warnings.Add($"The start date is missing: {label}.");
        if (to < from) _warnings.Add($"The end date is before the start date: {label}.");
        if (string.IsNullOrWhiteSpace(item.Description)) _warnings.Add($"The description is missing: {label}.");

        return new ExperienceItem(
            Guid.NewGuid(),
            Limit(item.Employer, CandidateProfileValidator.MaxTitleLength),
            Limit(item.Title, CandidateProfileValidator.MaxTitleLength),
            from ?? default,
            to,
            Limit(item.Description, CandidateProfileValidator.MaxExperienceDescriptionLength),
            KeepKnown(item.Technologies, "technologies"));
    }

    private EducationItem BuildEducation(ExtractedEducation item)
    {
        WarnIfNotInDocument("institution", item.Institution);
        WarnAboutMissingMonth($"{item.Description}, {item.Institution}", item.FromDate, item.ToDate);
        return new EducationItem(
            Guid.NewGuid(),
            Limit(item.Institution, CandidateProfileValidator.MaxTitleLength),
            Limit(item.Description, CandidateProfileValidator.MaxEducationDescriptionLength),
            ParseDate(item.FromDate),
            ParseDate(item.ToDate));
    }

    private List<SkillItem> BuildSkills(IReadOnlyList<ExtractedSkill> extracted)
    {
        var known = KeepKnown(extracted.Select(x => x.Name), "skills");
        var skills = known.Select(name => extracted.First(x => Matches(x.Name, name))).ToList();

        WarnAboutDefault("proficiency", skills.Where(x => x.Proficiency is null).Select(x => x.Name));
        return [.. skills.Select(x => new SkillItem(x.Name.Trim(), x.Proficiency ?? SkillProficiency.Intermediate))];
    }

    private List<LanguageItem> BuildLanguages(IReadOnlyList<ExtractedLanguage> extracted)
    {
        var known = KeepKnown(extracted.Select(x => x.Language), "languages");
        var languages = known.Select(name => extracted.First(x => Matches(x.Language, name))).ToList();

        WarnAboutDefault("fluency", languages.Where(x => x.Fluency is null).Select(x => x.Language));
        return
        [
            .. languages.Select(x => new LanguageItem(
                Guid.NewGuid(),
                Limit(x.Language, CandidateProfileValidator.MaxLanguageLength),
                x.Fluency ?? LanguageProficiency.Intermediate))
        ];
    }

    private List<string> KeepKnown(IEnumerable<string> names, string kind)
    {
        var all = names
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var invented = all.Where(x => !IsInDocument(x)).ToList();
        if (invented.Count > 0)
            _warnings.Add($"Left out {kind} that are not in the document: {string.Join(", ", invented)}.");

        return [.. all.Except(invented)];
    }

    private void WarnAboutDefault(string kind, IEnumerable<string> names)
    {
        var list = string.Join(", ", names);
        if (list.Length > 0)
            _warnings.Add($"The document does not state the {kind}, so it was set to Intermediate: {list}.");
    }

    private void WarnAboutMissingMonth(string label, params string?[] dates)
    {
        if (dates.Any(x => x?.Trim().Length == 4))
            _warnings.Add($"Only a year is stated, so the month was set to January: {label}.");
    }

    private void WarnIfNotInDocument(string kind, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !IsInDocument(value))
            _warnings.Add($"This {kind} is not in the document exactly as written: {value.Trim()}.");
    }

    private bool IsInDocument(string value)
    {
        var found = _document.Contains(Normalize(value), StringComparison.OrdinalIgnoreCase);
        CheckedValues++;
        if (found) FoundValues++;
        return found;
    }

    private static bool Matches(string left, string right) =>
        left.Trim().Equals(right, StringComparison.OrdinalIgnoreCase);

    // Line breaks and spacing depend on the layout of the document, so they are ignored.
    private static string Normalize(string value) => WhitespaceRegex().Replace(value, "");

    private static string Limit(string? value, int maxLength)
    {
        var text = value?.Trim() ?? "";
        return text.Length <= maxLength ? text : text[..maxLength];
    }

    private static DateTime? ParseDate(string? value) =>
        DateTime.TryParseExact(
            value?.Trim(), ["yyyy-MM", "yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
