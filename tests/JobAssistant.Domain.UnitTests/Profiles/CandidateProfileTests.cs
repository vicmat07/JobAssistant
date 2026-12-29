using JobAssistant.Domain.ProfileImports;
using JobAssistant.Domain.Profiles;

namespace JobAssistant.Domain.UnitTests.Profiles;

public class CandidateProfileTests
{
    [Fact]
    public void Editing_replaces_the_details_but_not_the_id_and_status()
    {
        var draft = Create("Jane", ProfileStatus.Draft, "C#", "SQL");
        var id = draft.Id;

        draft.ReplaceDetails(Create("Jane Doe", ProfileStatus.Approved, "Go"));

        Assert.Equal((id, ProfileStatus.Draft, "Jane Doe"), (draft.Id, draft.Status, draft.Name));
        Assert.Equal("Go", Assert.Single(draft.Skills).Name);
    }

    [Fact]
    public void A_draft_is_approved_once()
    {
        var draft = Create("Jane", ProfileStatus.Draft);

        draft.Approve();

        Assert.Equal(ProfileStatus.Approved, draft.Status);
        Assert.Throws<InvalidOperationException>(draft.Approve);
    }

    [Fact]
    public void The_document_text_is_not_kept_after_an_import()
    {
        var import = new ProfileImport("cv.pdf", "Personal data");

        import.Fail("Reason");

        Assert.Null(import.DocumentText);
        Assert.Throws<InvalidOperationException>(() => import.Complete(Guid.NewGuid(), []));
    }

    private static CandidateProfile Create(string name, ProfileStatus status, params string[] skills) => new(
        Guid.NewGuid(), name, "", [], [], [], skills.Select(x => new SkillItem(x, SkillProficiency.Advanced)), status: status);
}
