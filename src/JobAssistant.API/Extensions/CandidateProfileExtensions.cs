using JobAssistant.API.Models;
using JobAssistant.Domain.Models;

namespace JobAssistant.API.Extensions;

public static class CandidateProfileExtensions
{
    public static CandidateProfile ToCandidateProfile(this CreateProfileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new CandidateProfile(
            Guid.NewGuid(),
            request.Name,
            request.Summary ?? string.Empty,
            [
                .. request.ExperienceItems.Select(i => new ExperienceItem(
                    Guid.NewGuid(), i.Employer, i.Title, i.FromDate, i.ToDate, i.Description, [.. i.Technologies ?? []]))
            ],
            [
                .. (request.Languages ?? []).Select(l => new LanguageItem(
                    Guid.NewGuid(), l.Language, l.Fluency))
            ],
            [
                .. (request.EducationItems ?? []).Select(e => new EducationItem(
                    Guid.NewGuid(), e.Institution, e.Description, e.FromDate, e.ToDate))
            ],
            [.. request.Skills.Select(s => new SkillItem(s.Name, s.Proficiency))],
            NullIfBlank(request.Email),
            NullIfBlank(request.Phone),
            NullIfBlank(request.Location));
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
