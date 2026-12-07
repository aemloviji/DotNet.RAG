namespace DotNet.RAG.Domain.Entities;

public sealed class DocumentChunk
{
    private DocumentChunk() { }

    public DocumentChunk(Guid documentId, string content, int chunkIndex, float[]? embedding = null)
    {
        if (documentId == Guid.Empty) throw new ArgumentException("Document ID is required.", nameof(documentId));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Chunk content is required.", nameof(content));
        if (chunkIndex < 0) throw new ArgumentOutOfRangeException(nameof(chunkIndex));

        Id = Guid.NewGuid();
        DocumentId = documentId;
        Content = content;
        ChunkIndex = chunkIndex;
        Embedding = embedding?.ToArray();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public int ChunkIndex { get; private set; }
    /// <summary>Embedding data remains a plain array in Domain; its pgvector mapping is Infrastructure-owned.</summary>
    public float[]? Embedding { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Document? Document { get; private set; }
}
