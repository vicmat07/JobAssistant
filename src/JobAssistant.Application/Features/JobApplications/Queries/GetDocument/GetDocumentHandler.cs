using JobAssistant.Application.Common;
using JobAssistant.Application.Common.Persistence;
using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Queries.GetDocument;

public class GetDocumentHandler(ApplicationDbContext context, IDocumentRenderer renderer)
{
    public async Task<Result<DocumentFile>> HandleAsync(
        Guid applicationId, DocumentType type, CancellationToken cancellationToken)
    {
        var submission = await context.FindApplicationAsync(applicationId, cancellationToken);
        var draft = submission?.Drafts.MaxBy(x => x.CreatedAt);

        return type switch
        {
            DocumentType.FitReport when submission?.FitReport is { } report =>
                new DocumentFile("fit-report.docx", renderer.RenderFitReport(submission.JobInformation, report)),
            DocumentType.Resume when draft is not null =>
                new DocumentFile("resume.docx", renderer.RenderResume(draft.Resume)),
            DocumentType.CoverLetter when draft is not null =>
                new DocumentFile("cover-letter.docx", renderer.RenderCoverLetter(draft.CoverLetter)),
            _ => Error.NotFound($"No {type} document is available for job application {applicationId}.")
        };
    }
}
