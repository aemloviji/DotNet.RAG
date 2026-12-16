namespace DotNet.RAG.Application.VectorSearch;

/// <summary>
/// A cosine-distance-ranked chunk. SimilarityScore is 1 - Distance; it is not a calibrated probability or confidence score.
/// </summary>
public sealed record VectorSearchResult(
    Guid DocumentId,
    Guid DocumentChunkId,
    string FileName,
    string Content,
    int ChunkIndex,
    double Distance,
    double SimilarityScore);
