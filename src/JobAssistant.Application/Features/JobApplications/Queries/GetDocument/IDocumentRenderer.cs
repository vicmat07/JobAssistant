using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Queries.GetDocument;

/// <summary>Turns the stored, structured content into Word documents.</summary>
public interface IDocumentRenderer
{
    byte[] RenderFitReport(JobInformation job, FitReport report);

    byte[] RenderResume(ResumeContent resume);

    byte[] RenderCoverLetter(CoverLetterContent coverLetter);
}
