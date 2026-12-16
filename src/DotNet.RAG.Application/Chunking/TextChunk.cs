namespace DotNet.RAG.Application.Chunking;

public sealed record TextChunk(
    Guid DocumentId,
    int ChunkIndex,
    string Content,
    int TokenCount,
    int StartOffset,
    int EndOffset);
