using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.Profiles;

namespace JobAssistant.Application.Features.JobApplications.Writing;

internal class QualityReviewAgent(IStructuredLlmClient llmClient) : IAgent<ReviewInput, ReviewOutput>
{
    public async Task<ReviewOutput> ExecuteAsync(ReviewInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        
        return await llmClient.ExecuteAsync<ReviewOutput>(
            """
            You are the Quality and Fact-Checking Agent. Statements come from a resume and cover letter.
            CandidateFacts is everything known to be true about the candidate. Check each statement against it.
            Return exactly one entry in Results per statement:
            - StatementId: the Id of the statement.
            - Claims: everything the statement says about the candidate, split into single claims:
              - Kind: "Background" for past work, experience, skills, skill levels, qualifications and results.
                "Intention" for applying, interest, motivation, confidence, being a good fit, wanting to
                contribute or talk, and thanks.
              - FactIds: the Ids of the facts that state it, such as ["F2", "F7"]. Empty when no fact does.
              - Supported: true when those facts state all of it. False for anything added, such as a result, a
                quality like "robust" or "scalable", teamwork, a higher skill level, or using a skill in a job
                the facts do not connect it to.
            Rephrasing a fact and combining facts is supported.
            """, input, cancellationToken);
    }
}

internal record ReviewInput(
    string? JobTitle,
    string? Company,
    IReadOnlyList<ProfileFact> CandidateFacts,
    IReadOnlyList<ReviewStatement> Statements);

internal record ReviewStatement(int Id, string Text);
    
internal record ReviewOutput(IReadOnlyList<ReviewResult> Results);

internal record ReviewResult(int StatementId, IReadOnlyList<ReviewedClaim> Claims);

internal record ReviewedClaim(string Claim, ClaimKind Kind, IReadOnlyList<string> FactIds, bool Supported);

internal enum ClaimKind
{
    Background,
    Intention
}
