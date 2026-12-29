using JobAssistant.Application.Common;

namespace JobAssistant.Application.Features.ProfileImports.Commands.ImportProfile;

public interface IDocumentTextExtractor
{
    /// <summary>Returns the text in reading order, or a validation error when the document cannot be used.</summary>
    Result<string> Extract(byte[] document);
}
