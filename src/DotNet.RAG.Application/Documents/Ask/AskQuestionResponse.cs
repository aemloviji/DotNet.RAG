using DotNet.RAG.Application.Chat;

namespace DotNet.RAG.Application.Documents.Ask;

public sealed record AskQuestionResponse(
    string Question,
    string Answer,
    IReadOnlyList<SourceReference> Sources,
    string Model,
    ChatUsage? Usage);

public sealed record SourceReference(
    Guid DocumentId,
    Guid DocumentChunkId,
    string FileName,
    int ChunkIndex,
    string Content,
    double SimilarityScore);
