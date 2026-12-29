using JobAssistant.Application.Features.Profiles;

namespace JobAssistant.Application.UnitTests.Features.Profiles;

public class ProfileFactsTests
{
    private readonly ProfileFacts _facts = new(TestData.Profile, new DateOnly(2024, 5, 1));

    [Fact]
    public void Facts_cover_the_profile_with_durations()
    {
        var texts = _facts.All.Select(x => x.Text).ToList();

        Assert.Contains("Senior Engineer at Contoso, Mar 2021 – Present (3 years 2 months)", texts);
        Assert.Contains("Technologies used at Contoso: C#, Azure", texts);
        Assert.Contains("BSc, State University (Dec 2017)", texts);
        Assert.Contains("SQL Server (Advanced)", texts);
        Assert.Contains("Lisbon", texts);
    }

    [Fact]
    public void Email_and_phone_never_reach_the_agents() =>
        Assert.DoesNotContain(_facts.All, x => x.Text.Contains("jane@") || x.Text.Contains("555"));

    [Fact]
    public void Unknown_ids_are_ignored()
    {
        var evidence = Assert.Single(_facts.Resolve(["F1", " f1", "F99", "C#"]));

        Assert.Equal("Engineer", evidence.Text);
    }
}
