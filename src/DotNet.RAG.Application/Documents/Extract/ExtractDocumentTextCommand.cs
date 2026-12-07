using MediatR;

namespace DotNet.RAG.Application.Documents.Extract;

public sealed record ExtractDocumentTextCommand(Guid DocumentId) : IRequest<ExtractDocumentTextResponse>;
