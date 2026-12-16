namespace DotNet.RAG.Application.VectorSearch;

public interface IVectorSearchService
{
    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        IReadOnlyList<float> queryEmbedding,
        int topK,
        Guid? documentId,
        CancellationToken cancellationToken);
}
