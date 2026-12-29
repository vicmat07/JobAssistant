using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.Features.Profiles;

/// <summary>The candidate as shown to API clients and to the agents.</summary>
public record CandidateProfileDto(
    Guid Id,
    string Name,
    string Summary,
    IReadOnlyList<ExperienceDto> ExperienceItems,
    IReadOnlyList<LanguageDto> Languages,
    IReadOnlyList<EducationDto> EducationItems,
    IReadOnlyList<SkillItem> Skills,
    string? Email = null,
    string? Phone = null,
    string? Location = null,
    ProfileStatus Status = ProfileStatus.Approved)
{
    public static CandidateProfileDto FromDomain(CandidateProfile profile) => new(
        profile.Id,
        profile.Name,
        profile.Summary,
        [
            .. profile.ExperienceItems
                .OrderByDescending(x => x.ToDate ?? DateTime.MaxValue)
                .ThenByDescending(x => x.FromDate)
                .Select(x => new ExperienceDto(
                    x.Employer, x.Title, DateOnly.FromDateTime(x.FromDate), ToDateOnly(x.ToDate), x.Description, [.. x.Technologies]))
        ],
        [.. profile.Languages.Select(x => new LanguageDto(x.Language, x.Fluency))],
        [
            .. profile.EducationItems
                .OrderByDescending(x => x.ToDate ?? DateTime.MaxValue)
                .Select(x => new EducationDto(x.Institution, x.Description, ToDateOnly(x.FromDate), ToDateOnly(x.ToDate)))
        ],
        [.. profile.Skills],
        profile.Email,
        profile.Phone,
        profile.Location,
        profile.Status);

    private static DateOnly? ToDateOnly(DateTime? value) =>
        value is { } date ? DateOnly.FromDateTime(date) : null;
}

public record ExperienceDto(
    string Employer,
    string Title,
    DateOnly FromDate,
    DateOnly? ToDate,
    string Description,
    IReadOnlyList<string> Technologies);

public record LanguageDto(string Language, LanguageProficiency Fluency);

public record EducationDto(string Institution, string Description, DateOnly? FromDate, DateOnly? ToDate);
