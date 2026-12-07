namespace DotNet.RAG.Application.TextExtraction;

public interface IDocumentTextExtractor
{
    bool Supports(string contentType, string fileName);
    Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken = default);
}
