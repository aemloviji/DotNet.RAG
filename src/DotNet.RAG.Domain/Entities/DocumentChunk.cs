namespace DotNet.RAG.Domain.Entities;

public sealed class DocumentChunk
{
    private DocumentChunk() { }

    public DocumentChunk(
        Guid documentId,
        string content,
        int chunkIndex,
        int tokenCount,
        int startOffset,
        int endOffset,
        float[]? embedding = null)
    {
        if (documentId == Guid.Empty) throw new ArgumentException("Document ID is required.", nameof(documentId));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Chunk content is required.", nameof(content));
        if (chunkIndex < 0) throw new ArgumentOutOfRangeException(nameof(chunkIndex));
        if (tokenCount < 0) throw new ArgumentOutOfRangeException(nameof(tokenCount));
        if (startOffset < 0) throw new ArgumentOutOfRangeException(nameof(startOffset));
        if (endOffset <= startOffset) throw new ArgumentOutOfRangeException(nameof(endOffset));

        Id = Guid.NewGuid();
        DocumentId = documentId;
        Content = content;
        ChunkIndex = chunkIndex;
        TokenCount = tokenCount;
        StartOffset = startOffset;
        EndOffset = endOffset;
        Embedding = embedding?.ToArray();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public int ChunkIndex { get; private set; }
    public int TokenCount { get; private set; }
    public int StartOffset { get; private set; }
    public int EndOffset { get; private set; }
    /// <summary>Embedding data remains a plain array in Domain; its pgvector mapping is Infrastructure-owned.</summary>
    public float[]? Embedding { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Document? Document { get; private set; }

    public void SetEmbedding(IEnumerable<float> embedding)
    {
        ArgumentNullException.ThrowIfNull(embedding);
        var values = embedding.ToArray();
        if (values.Length == 0)
            throw new ArgumentException("Embedding must contain at least one value.", nameof(embedding));

        Embedding = values;
    }
}
