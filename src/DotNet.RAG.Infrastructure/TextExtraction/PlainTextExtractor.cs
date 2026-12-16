using System.Text;
using DotNet.RAG.Application.TextExtraction;

namespace DotNet.RAG.Infrastructure.TextExtraction;

public sealed class PlainTextExtractor : IDocumentTextExtractor
{
    public bool Supports(string contentType, string fileName) =>
        contentType.Equals("text/plain", StringComparison.OrdinalIgnoreCase) ||
        fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

    public async Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken = default)
    {
        try
        {
            var bom = new byte[3];
            var read = await content.ReadAsync(bom.AsMemory(0, bom.Length), cancellationToken);
            var hasBom = read >= 3 && bom[0] == 0xef && bom[1] == 0xbb && bom[2] == 0xbf;

            content.Position = hasBom ? 3 : 0;
            using var reader = new StreamReader(content, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            return await reader.ReadToEndAsync(cancellationToken);
        }
        catch (DecoderFallbackException exception)
        {
            throw new DocumentTextExtractionException("The text file is not valid UTF-8.", exception);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            throw new DocumentTextExtractionException("The text file could not be read.", exception);
        }
    }
}
