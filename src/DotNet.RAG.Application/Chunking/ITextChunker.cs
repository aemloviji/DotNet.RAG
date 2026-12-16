namespace DotNet.RAG.Application.Chunking;

public interface ITextChunker
{
    IReadOnlyList<TextChunk> Chunk(Guid documentId, string text, TextChunkingOptions options);
}
