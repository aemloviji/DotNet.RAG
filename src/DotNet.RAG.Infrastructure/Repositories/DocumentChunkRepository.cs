using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DotNet.RAG.Infrastructure.Repositories;

public sealed class DocumentChunkRepository(ApplicationDbContext dbContext) :
    IDocumentChunkRepository,
    IDocumentEmbeddingRepository
{
    public async Task ReplaceAsync(
        Guid documentId,
        IReadOnlyCollection<DocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        var existingChunks = await dbContext.DocumentChunks
            .Where(chunk => chunk.DocumentId == documentId)
            .ToListAsync(cancellationToken);

        dbContext.DocumentChunks.RemoveRange(existingChunks);
        await dbContext.DocumentChunks.AddRangeAsync(chunks, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DocumentChunk>> GetChunksAsync(
        Guid documentId,
        CancellationToken cancellationToken = default) =>
        await dbContext.DocumentChunks
            .Where(chunk => chunk.DocumentId == documentId)
            .OrderBy(chunk => chunk.ChunkIndex)
            .ToListAsync(cancellationToken);

    public async Task SaveEmbeddingsAsync(
        IReadOnlyCollection<DocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        dbContext.DocumentChunks.UpdateRange(chunks);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
