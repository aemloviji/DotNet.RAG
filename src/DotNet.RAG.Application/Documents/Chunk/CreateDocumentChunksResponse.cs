using DotNet.RAG.Application.Chunking;

namespace DotNet.RAG.Application.Documents.Chunk;

public sealed record CreateDocumentChunksResponse(Guid DocumentId, IReadOnlyList<TextChunk> Chunks);
