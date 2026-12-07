namespace DotNet.RAG.Application.Documents.Extract;

public sealed record ExtractDocumentTextResponse(
    Guid DocumentId,
    string FileName,
    string ContentType,
    string Status,
    string Text);
