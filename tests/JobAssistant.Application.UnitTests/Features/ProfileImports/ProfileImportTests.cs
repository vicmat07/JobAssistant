using JobAssistant.Application.Features.ProfileImports.Extraction;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Application.UnitTests.Features.ProfileImports;

public class ProfileImportTests
{
    [Theory]
    [InlineData("+351 912 345 678", "+351 912 345 678")]
    [InlineData("(555) 010-0199", "(555) 010-0199")]
    [InlineData("Phone: 0171 / 5550199.", "0171 / 5550199")]
    [InlineData("01/2015 - 12/2019", null)]
    [InlineData("2015-2019", null)]
    [InlineData("Managed 1500000 users", null)]
    public void Phone_numbers_are_told_apart_from_periods(string text, string? expected) =>
        Assert.Equal(expected, ContactDetails.Extract(text).Phone);

    [Fact]
    public void Contact_details_are_removed_from_the_text()
    {
        var contact = ContactDetails.Extract("Maria Silva\nmaria.silva@example.com | +351 912 345 678\nContoso 2015 - 2019");

        Assert.Equal("maria.silva@example.com", contact.Email);
        Assert.DoesNotContain("@", contact.RemainingText);
        Assert.DoesNotContain("912", contact.RemainingText);
        Assert.Contains("Contoso 2015 - 2019", contact.RemainingText);
    }

    [Fact]
    public void Invented_skills_are_dropped_and_assumptions_are_reported()
    {
        var builder = new ProfileDraftBuilder("Maria Silva\nEngineer at Con-\ntoso\nC#, Azure\nEnglish");

        var profile = builder.Build(new ExtractionOutput(
            "Maria Silva", null, "Porto",
            [new ExtractedExperience("Contoso", "Engineer", "2019-03", null, "Built APIs", ["azure", "Kubernetes"])],
            [],
            [new ExtractedSkill("C#", null), new ExtractedSkill("Rust", SkillProficiency.Advanced)],
            [new ExtractedLanguage("English", null)]), "maria@example.com", null);

        Assert.Equal(ProfileStatus.Draft, profile.Status);
        Assert.Equal(new SkillItem("C#", SkillProficiency.Intermediate), Assert.Single(profile.Skills));
        var experience = Assert.Single(profile.ExperienceItems);
        Assert.Equal(["azure"], experience.Technologies);
        Assert.Equal(new DateTime(2019, 3, 1), experience.FromDate);
        string[] expected = ["Kubernetes", "Rust", "Porto", "set to Intermediate: C#", "set to Intermediate: English", "No phone number"];
        Assert.All(expected, x => Assert.Contains(builder.Warnings, warning => warning.Contains(x)));
        Assert.Equal((5, 9), (builder.FoundValues, builder.CheckedValues));
    }

    [Fact]
    public void Missing_and_contradicting_dates_are_reported()
    {
        var builder = new ProfileDraftBuilder("Contoso Engineer");

        builder.Build(new ExtractionOutput(
            "X", null, null,
            [
                new ExtractedExperience("Contoso", "Engineer", "Spring 2019", null, "Text", []),
                new ExtractedExperience("Contoso", "Engineer", "2020", "2019", "Text", [])
            ],
            [], [], []), null, null);

        Assert.Contains("The start date is missing: Engineer at Contoso.", builder.Warnings);
        Assert.Contains("Only a year is stated, so the month was set to January: Engineer at Contoso.", builder.Warnings);
        Assert.Contains("The end date is before the start date: Engineer at Contoso.", builder.Warnings);
    }
}
