using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Application.TextExtraction;

public interface IDocumentTextReader
{
    Task<string> ReadAsync(Document document, CancellationToken cancellationToken = default);
}
