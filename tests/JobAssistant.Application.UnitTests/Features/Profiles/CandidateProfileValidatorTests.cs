using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.UnitTests.Features.Profiles;

public class CandidateProfileValidatorTests
{
    private static readonly DateTime Start = new(2020, 1, 1);

    [Fact]
    public void Profile_without_education_is_valid() => Assert.True(IsValid(Start.AddYears(1)));

    [Fact]
    public void Open_ended_experience_is_valid() => Assert.True(IsValid(null));

    [Fact]
    public void Experience_cannot_end_before_it_starts() => Assert.False(IsValid(Start.AddDays(-1)));

    [Fact]
    public void Every_education_item_needs_a_valid_period() => Assert.False(IsValid(
        null,
        new EducationItem(Guid.NewGuid(), "University", "BSc", Start, Start.AddYears(4)),
        new EducationItem(Guid.NewGuid(), "University", "MSc", Start, Start.AddYears(-1))));

    [Theory]
    [InlineData(null, true)]
    [InlineData("jane@example.com", true)]
    [InlineData("jane", false)]
    public void Email_is_optional_but_must_be_an_address(string? email, bool expected) =>
        Assert.Equal(expected, Validate(null, [], email));

    private static bool IsValid(DateTime? experienceEnd, params EducationItem[] education) =>
        Validate(experienceEnd, education);

    private static bool Validate(DateTime? experienceEnd, EducationItem[] education, string? email = null) =>
        new CandidateProfileValidator().Validate(new CandidateProfile(
            Guid.NewGuid(), "Jane", "",
            [new ExperienceItem(Guid.NewGuid(), "Contoso", "Engineer", Start, experienceEnd, "Built APIs", [])],
            [], education, [new SkillItem("C#", SkillProficiency.Advanced)], email)).IsValid;
}
