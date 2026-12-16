using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.VectorSearch;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Application.Documents.Search;

public sealed class SearchDocumentChunksQueryHandler(
    IVectorSearchService vectorSearchService,
    IOptions<VectorSearchOptions> options)
    : MediatR.IRequestHandler<SearchDocumentChunksQuery, IReadOnlyList<VectorSearchResult>>
{
    public async Task<IReadOnlyList<VectorSearchResult>> Handle(
        SearchDocumentChunksQuery request,
        CancellationToken cancellationToken)
    {
        var embedding = request.QueryEmbedding;
        if (embedding is null || embedding.Count == 0)
            throw new ArgumentException("Query embedding is required.", nameof(request.QueryEmbedding));
        if (embedding.Any(value => !float.IsFinite(value)))
            throw new ArgumentException("Query embedding values must be finite.", nameof(request.QueryEmbedding));

        var searchOptions = options.Value;
        var topK = request.TopK ?? searchOptions.DefaultTopK;
        if (topK < 1 || topK > searchOptions.MaxTopK)
            throw new ArgumentOutOfRangeException(
                nameof(request.TopK),
                topK,
                $"TopK must be between 1 and {searchOptions.MaxTopK}.");
        if (request.DocumentId == Guid.Empty)
            throw new ArgumentException("Document ID cannot be empty.", nameof(request.DocumentId));

        cancellationToken.ThrowIfCancellationRequested();
        return await vectorSearchService.SearchAsync(
            embedding,
            topK,
            request.DocumentId,
            cancellationToken);
    }
}
