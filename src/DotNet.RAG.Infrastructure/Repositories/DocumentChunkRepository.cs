using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DotNet.RAG.Infrastructure.Repositories;

public sealed class DocumentChunkRepository(ApplicationDbContext dbContext) : IDocumentChunkRepository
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
}
