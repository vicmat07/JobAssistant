using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.UnitTests;

internal static class TestData
{
    public static readonly CandidateProfileDto Profile = new(
        Guid.NewGuid(),
        "Jane Doe",
        "Engineer",
        [
            new ExperienceDto("Contoso", "Senior Engineer", new DateOnly(2021, 3, 1), null, "Built APIs", ["C#", "Azure"]),
            new ExperienceDto("Fabrikam", "Engineer", new DateOnly(2018, 1, 1), new DateOnly(2021, 2, 1), "Kept the lights on", [])
        ],
        [new LanguageDto("English", LanguageProficiency.Native)],
        [new EducationDto("State University", "BSc", null, new DateOnly(2017, 12, 1))],
        [new SkillItem("SQL Server", SkillProficiency.Advanced)],
        "jane@example.com",
        "+1 555 0100",
        "Lisbon");
}
