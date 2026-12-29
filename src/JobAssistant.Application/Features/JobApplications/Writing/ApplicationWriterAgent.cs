using JobAssistant.Application.Common.Llm;
using JobAssistant.Application.Features.Profiles;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Writing;

internal class ApplicationWriterAgent(IStructuredLlmClient llmClient) : IAgent<WriterInput, WriterOutput>
{
    public async Task<WriterOutput> ExecuteAsync(WriterInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        
        return await llmClient.ExecuteAsync<WriterOutput>(
            """
            You are the Application Writer Agent. Tailor a resume and cover letter to this job using only
            CandidateFacts and Positions. Reorder and rephrase, but never invent or inflate technologies,
            achievements, metrics, dates, titles, employers, education, or certifications. JobRequirements say what
            the employer wants and are not evidence about the candidate; never claim one whose Verdict is "Missing".
            Do not say where or how a skill was used unless a fact says so, and do not exaggerate: write
            words like "extensive", "deep", "expert", "fluent", "robust" or "scalable" only when a fact does.

            - ResumeHeadline: a short professional title supported by the facts.
            - ProfessionalSummary: two to four sentences without "I", stressing what matters for this job.
            - CoreSkills: skills and technologies copied exactly from AvailableSkills, most relevant first.
            - Experience: one entry per item in Positions, with its Index as PositionIndex. Bullets rephrase what
              its Description and Technologies state and nothing more. One bullet is enough for a short
              description; do not add teamwork, results or qualities it does not mention.
            - CoverLetterOpening: one paragraph naming the job, and the company when known.
            - CoverLetterBody: one to three paragraphs, each linking facts to what the employer asks for.
            - CoverLetterClosing: one short paragraph inviting the next step.
            The letter is specific and professional. The greeting, signature and contact details are added later,
            so leave them out.

            When Corrections is not empty, an earlier version was rejected for those reasons. Avoid all of them.
            """, input, cancellationToken);
    }
}

internal record WriterInput(
    string? JobTitle,
    string? Company,
    IReadOnlyList<WriterRequirement> JobRequirements,
    IReadOnlyList<ProfileFact> CandidateFacts,
    IReadOnlyList<WriterPosition> Positions,
    IReadOnlyList<string> AvailableSkills,
    IReadOnlyList<string> Corrections);

internal record WriterRequirement(string Description, RequirementVerdict Verdict);

internal record WriterPosition(
    int Index, string Title, string Employer, string Description, IReadOnlyList<string> Technologies);
    
internal record WriterOutput(
    string ResumeHeadline,
    string ProfessionalSummary,
    IReadOnlyList<string> CoreSkills,
    IReadOnlyList<WrittenExperience> Experience,
    string CoverLetterOpening,
    IReadOnlyList<string> CoverLetterBody,
    string CoverLetterClosing);

internal record WrittenExperience(int PositionIndex, IReadOnlyList<string> Bullets);
