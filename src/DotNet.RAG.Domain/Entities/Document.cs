using DotNet.RAG.Domain.Enums;

namespace DotNet.RAG.Domain.Entities;

public sealed partial class Document
{
    private readonly List<DocumentChunk> _chunks = [];
    private Document() { }

    public Document(string fileName, string contentType, long fileSize, string storagePath)
    {
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name is required.", nameof(fileName));
        if (string.IsNullOrWhiteSpace(contentType)) throw new ArgumentException("Content type is required.", nameof(contentType));
        if (fileSize <= 0) throw new ArgumentOutOfRangeException(nameof(fileSize), "File size must be greater than zero.");
        if (string.IsNullOrWhiteSpace(storagePath)) throw new ArgumentException("Storage path is required.", nameof(storagePath));

        Id = Guid.NewGuid();
        FileName = fileName;
        ContentType = contentType;
        FileSize = fileSize;
        StoragePath = storagePath;
        Status = DocumentStatus.Uploaded;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSize { get; private set; }
    public string StoragePath { get; private set; } = string.Empty;
    public DocumentStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<DocumentChunk> Chunks => _chunks.AsReadOnly();

    public void MarkFailed()
    {
        Status = DocumentStatus.Failed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public DocumentChunk AddChunk(
        string content,
        int chunkIndex,
        int tokenCount,
        int startOffset,
        int endOffset,
        float[]? embedding = null)
    {
        var chunk = new DocumentChunk(Id, content, chunkIndex, tokenCount, startOffset, endOffset, embedding);
        _chunks.Add(chunk);
        UpdatedAt = DateTimeOffset.UtcNow;
        return chunk;
    }
}
