using System.Text;
using DotNet.RAG.Application.TextExtraction;
using DocumentFormat.OpenXml.Packaging;

namespace DotNet.RAG.Infrastructure.TextExtraction;

public sealed class DocxTextExtractor : IDocumentTextExtractor
{
    public bool Supports(string contentType, string fileName) =>
        contentType.Equals("application/vnd.openxmlformats-officedocument.wordprocessingml.document", StringComparison.OrdinalIgnoreCase) ||
        fileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase);

    public async Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var document = WordprocessingDocument.Open(content, false);
            var body = document.MainDocumentPart?.Document?.Body;
            if (body is null) return string.Empty;

            var output = new StringBuilder();
            foreach (var element in body.Descendants())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (element is DocumentFormat.OpenXml.Wordprocessing.Paragraph paragraph)
                {
                    var text = paragraph.InnerText;
                    if (!string.IsNullOrWhiteSpace(text)) output.AppendLine(text);
                }
            }

            return output.ToString().TrimEnd();
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            throw new DocumentTextExtractionException("The DOCX could not be parsed.", exception);
        }
    }
}
