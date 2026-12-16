namespace DotNet.RAG.Application.Documents.Embeddings;

public sealed record GenerateDocumentEmbeddingsResponse(
    Guid DocumentId,
    int ChunksProcessed,
    int EmbeddingsGenerated,
    int ChunksSkipped);
