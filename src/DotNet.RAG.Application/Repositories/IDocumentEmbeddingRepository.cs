using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Application.Repositories;

public interface IDocumentEmbeddingRepository
{
    Task<IReadOnlyList<DocumentChunk>> GetChunksAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task SaveEmbeddingsAsync(
        IReadOnlyCollection<DocumentChunk> chunks,
        CancellationToken cancellationToken = default);
}
