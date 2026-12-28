using JobAssistant.Domain.Models;

namespace JobAssistant.Application.Abstractions;

/// <summary>Turns the stored, structured content into Word documents.</summary>
public interface IDocumentRenderer
{
    byte[] RenderFitReport(JobInformation job, FitReport report);

    byte[] RenderResume(ResumeContent resume);

    byte[] RenderCoverLetter(CoverLetterContent coverLetter);
}
