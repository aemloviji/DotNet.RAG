using MediatR;

namespace DotNet.RAG.Application.Documents.Chunk;

public sealed record CreateDocumentChunksCommand(Guid DocumentId) : IRequest<CreateDocumentChunksResponse>;
