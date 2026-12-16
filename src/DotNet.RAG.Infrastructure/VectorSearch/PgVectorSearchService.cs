using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.VectorSearch;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;

namespace DotNet.RAG.Infrastructure.VectorSearch;

public sealed class PgVectorSearchService(
    ApplicationDbContext dbContext,
    IOptions<DatabaseOptions> databaseOptions,
    IOptions<VectorSearchOptions> searchOptions) : IVectorSearchService
{
    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        IReadOnlyList<float> queryEmbedding,
        int topK,
        Guid? documentId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(queryEmbedding);
        if (queryEmbedding.Count == 0)
            throw new ArgumentException("Query embedding is required.", nameof(queryEmbedding));
        if (queryEmbedding.Count != databaseOptions.Value.EmbeddingDimensions)
            throw new ArgumentException(
                $"Query embedding has {queryEmbedding.Count} dimensions; {databaseOptions.Value.EmbeddingDimensions} are configured.",
                nameof(queryEmbedding));
        if (queryEmbedding.Any(value => !float.IsFinite(value)))
            throw new ArgumentException("Query embedding values must be finite.", nameof(queryEmbedding));
        if (topK < 1 || topK > searchOptions.Value.MaxTopK)
            throw new ArgumentOutOfRangeException(nameof(topK), topK, $"TopK must be between 1 and {searchOptions.Value.MaxTopK}.");
        if (documentId == Guid.Empty)
            throw new ArgumentException("Document ID cannot be empty.", nameof(documentId));

        var vector = new Vector(queryEmbedding.ToArray());
        return await dbContext.Database.SqlQuery<VectorSearchResult>($"""
            SELECT d."Id" AS "DocumentId",
                   c."Id" AS "DocumentChunkId",
                   d."FileName" AS "FileName",
                   c."Content" AS "Content",
                   c."ChunkIndex" AS "ChunkIndex",
                   (c."Embedding" <=> {vector})::double precision AS "Distance",
                   (1.0 - (c."Embedding" <=> {vector}))::double precision AS "SimilarityScore"
            FROM document_chunks AS c
            INNER JOIN documents AS d ON d."Id" = c."DocumentId"
            WHERE c."Embedding" IS NOT NULL
              AND (CAST({documentId} AS uuid) IS NULL OR d."Id" = CAST({documentId} AS uuid))
            ORDER BY c."Embedding" <=> {vector}
            LIMIT {topK}
            """).ToListAsync(cancellationToken);
    }
}
