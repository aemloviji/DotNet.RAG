using MediatR;

namespace DotNet.RAG.Application.Documents.Ask;

public sealed record AskQuestionQuery(
    string? Question,
    Guid? DocumentId = null,
    int? TopK = null) : IRequest<AskQuestionResponse>;
