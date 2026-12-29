using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Matching;

internal class RequirementMatchingAgent(IStructuredLlmClient llmClient) : IAgent<MatchingInput, MatchingOutput>
{
    public async Task<MatchingOutput> ExecuteAsync(MatchingInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        
        return await llmClient.ExecuteAsync<MatchingOutput>(
            """
            You are the Candidate Matching Agent. For each job requirement, decide whether the candidate meets it.
            CandidateFacts is everything known about the candidate. Never assume anything that is not in it.
            Return exactly one entry in Results per requirement:
            - RequirementId: the Id of the requirement.
            - FactIds: the Ids of the facts that are direct evidence, such as ["F2", "F7"]. Empty when there are none.
            - Explanation: one or two sentences on how those facts do or do not meet the requirement, naming what
              is missing. Do not mention Ids.
            - Verdict: "Met" when the facts clearly cover the requirement, "Partial" when they cover only part of
              it or something closely related, such as fewer years than asked or a similar technology, and
              "Missing" otherwise.
            """, input, cancellationToken);
    }
}

internal sealed record MatchingInput(
    IReadOnlyList<NumberedRequirement> Requirements,
    IReadOnlyList<ProfileFact> CandidateFacts);

internal sealed record NumberedRequirement(int Id, string Description);
    
internal sealed record MatchingOutput(IReadOnlyList<RequirementResult> Results);

internal sealed record RequirementResult(
    int RequirementId,
    IReadOnlyList<string> FactIds,
    string Explanation,
    RequirementVerdict Verdict);
