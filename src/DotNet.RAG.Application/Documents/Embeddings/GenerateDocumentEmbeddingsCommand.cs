using MediatR;

namespace DotNet.RAG.Application.Documents.Embeddings;

public sealed record GenerateDocumentEmbeddingsCommand(Guid DocumentId) : IRequest<GenerateDocumentEmbeddingsResponse>;
