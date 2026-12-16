using DotNet.RAG.Application.Documents.Extract;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Infrastructure.TextExtraction;

public sealed class DocumentTextReader(
    IDocumentStorageService storage,
    IDocumentTextExtractorSelector extractorSelector) : IDocumentTextReader
{
    public async Task<string> ReadAsync(Document document, CancellationToken cancellationToken = default)
    {
        var extractor = extractorSelector.Select(document.ContentType, document.FileName)
            ?? throw new UnsupportedDocumentFormatException(document.ContentType);

        await using var stream = await storage.DownloadAsync(document.StoragePath, cancellationToken);
        return await extractor.ExtractAsync(stream, cancellationToken);
    }
}
