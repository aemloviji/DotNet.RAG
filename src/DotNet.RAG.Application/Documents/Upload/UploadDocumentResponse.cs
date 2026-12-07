namespace DotNet.RAG.Application.Documents.Upload;

public sealed record UploadDocumentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSize,
    string StoragePath,
    string Status,
    DateTimeOffset CreatedAt);
