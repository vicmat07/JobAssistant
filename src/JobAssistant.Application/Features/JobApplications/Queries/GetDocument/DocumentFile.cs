using JobAssistant.Domain.JobApplications;

namespace JobAssistant.Application.Features.JobApplications.Queries.GetDocument;

public sealed record DocumentFile(string Name, byte[] Content);

public enum DocumentType
{
    FitReport,
    Resume,
    CoverLetter
}
