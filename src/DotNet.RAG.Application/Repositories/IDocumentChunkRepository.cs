using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Application.Repositories;

public interface IDocumentChunkRepository
{
    Task ReplaceAsync(Guid documentId, IReadOnlyCollection<DocumentChunk> chunks, CancellationToken cancellationToken = default);
}
