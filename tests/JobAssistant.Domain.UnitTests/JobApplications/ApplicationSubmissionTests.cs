using JobAssistant.Domain.JobApplications;
using JobAssistant.Domain.JobSearches;

namespace JobAssistant.Domain.UnitTests.JobApplications;

public class ApplicationSubmissionTests
{
    private static readonly JobInformation Job = new(null, null, "Description", null, null, []);

    [Theory]
    [InlineData(false, RequirementVerdict.Met, SubmissionStatus.Approved)]
    [InlineData(false, RequirementVerdict.Missing, SubmissionStatus.AwaitingApproval)]
    [InlineData(true, RequirementVerdict.Met, SubmissionStatus.AwaitingApproval)]
    [InlineData(true, RequirementVerdict.Missing, SubmissionStatus.NotMatched)]
    public void Fit_and_origin_decide_whether_approval_is_needed(bool fromSearch, RequirementVerdict verdict, SubmissionStatus expected) =>
        Assert.Equal(expected, CreateMatched(fromSearch, verdict).Status);

    [Fact]
    public void Documents_are_only_added_after_approval()
    {
        var submission = CreateMatched(fromSearch: true, RequirementVerdict.Met);
        Assert.Throws<InvalidOperationException>(() => submission.Complete(CreateDraft(passed: true)));

        submission.Approve();
        submission.Complete(CreateDraft(passed: true));

        Assert.Equal(SubmissionStatus.Completed, submission.Status);
        Assert.NotNull(submission.CompletedAt);
        Assert.Single(submission.Drafts);
    }

    [Fact]
    public void A_rejected_submission_cannot_be_approved()
    {
        var submission = CreateMatched(fromSearch: true, RequirementVerdict.Met);

        submission.Reject();

        Assert.Equal(SubmissionStatus.Rejected, submission.Status);
        Assert.Throws<InvalidOperationException>(submission.Approve);
    }

    [Theory]
    [InlineData(true, DraftStatus.Approved)]
    [InlineData(false, DraftStatus.InReview)]
    public void Draft_is_only_approved_when_the_fact_check_passed(bool passed, DraftStatus expected)
    {
        var draft = CreateDraft(passed);

        Assert.Equal(expected, draft.Status);
        Assert.Equal(passed, draft.ApprovedAt is not null);
    }

    private static ApplicationSubmission CreateMatched(bool fromSearch, RequirementVerdict verdict)
    {
        var submission = fromSearch
            ? ApplicationSubmission.FromSearch(new JobSearch(Guid.NewGuid(), "c#", null, 5, 24), "source:1", Job)
            : new ApplicationSubmission(Guid.NewGuid(), Job);
        submission.RecordMatch(Job, FitReport.Create(
            [RequirementAssessment.Create(new JobRequirement("C#", RequirementType.Required), verdict, "", [new Evidence("Skills", "C#")])]));
        return submission;
    }

    private static ApplicationDraft CreateDraft(bool passed) => new(
        new ResumeContent("Jane", "", "", [], [], [], []),
        new CoverLetterContent("Jane", null, null, null, null, null, "", "Letter", [], "", ""),
        new ValidationReport(passed, [], []));
}
