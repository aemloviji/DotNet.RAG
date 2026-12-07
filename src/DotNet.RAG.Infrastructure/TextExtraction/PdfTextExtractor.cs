using DotNet.RAG.Application.TextExtraction;

namespace DotNet.RAG.Infrastructure.TextExtraction;

public sealed class PdfTextExtractor : IDocumentTextExtractor
{
    public bool Supports(string contentType, string fileName) =>
        contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) ||
        fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    public async Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var document = UglyToad.PdfPig.PdfDocument.Open(content);
            if (document.GetPages().Any() is false) return string.Empty;

            var pages = new List<string>(document.NumberOfPages);
            foreach (var page in document.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                pages.Add(page.Text);
            }

            return string.Join("\n\n", pages);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            throw new DocumentTextExtractionException("The PDF could not be parsed.", exception);
        }
    }
}
