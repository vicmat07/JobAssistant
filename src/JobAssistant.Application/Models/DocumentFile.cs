namespace JobAssistant.Application.Models;

public sealed record DocumentFile(string Name, byte[] Content);

public enum DocumentType
{
    FitReport,
    Resume,
    CoverLetter
}
