using System.Text;
using JobAssistant.Application.Common;
using JobAssistant.Application.Features.ProfileImports.Commands.ImportProfile;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.ReadingOrderDetector;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;
using UglyToad.PdfPig.Exceptions;

namespace JobAssistant.Infrastructure.Features.ProfileImports;

internal class PdfTextExtractor(ILogger<PdfTextExtractor> logger) : IDocumentTextExtractor
{
    private const int MaxPages = 15;
    private const int MinTextLength = 100;

    public Result<string> Extract(byte[] document)
    {
        if (!document.AsSpan().StartsWith("%PDF-"u8))
            return Invalid("The file is not a PDF.");

        try
        {
            using var pdf = PdfDocument.Open(document);
            if (pdf.NumberOfPages > MaxPages)
                return Invalid($"The PDF has {pdf.NumberOfPages} pages; at most {MaxPages} are supported.");

            var text = new StringBuilder();
            foreach (var page in pdf.GetPages())
                AppendPage(text, page);

            return text.Length >= MinTextLength
                ? text.ToString()
                : Invalid("The PDF contains hardly any text. Scanned documents are not supported.");
        }
        catch (PdfDocumentEncryptedException)
        {
            return Invalid("The PDF is protected with a password.");
        }
        // The library throws many exception types for damaged files.
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogWarning(ex, "A PDF could not be read");
            return Invalid("The PDF could not be read. It may be damaged.");
        }
    }

    /// <summary>Resumes often have columns, so text is grouped into blocks before it is put in reading order.</summary>
    private static void AppendPage(StringBuilder text, Page page)
    {
        var words = page.GetWords(NearestNeighbourWordExtractor.Instance).ToList();
        if (words.Count == 0)
            return;

        var blocks = DocstrumBoundingBoxes.Instance.GetBlocks(words);
        foreach (var block in UnsupervisedReadingOrderDetector.Instance.Get(blocks))
            text.Append(block.Text.Normalize(NormalizationForm.FormKC)).Append("\n\n");
    }

    private static Error Invalid(string message) => Error.Validation("file", message);
}
