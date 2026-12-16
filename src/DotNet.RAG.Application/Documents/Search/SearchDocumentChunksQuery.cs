using DotNet.RAG.Application.VectorSearch;
using MediatR;

namespace DotNet.RAG.Application.Documents.Search;

public sealed record SearchDocumentChunksQuery(
    IReadOnlyList<float>? QueryEmbedding,
    int? TopK = null,
    Guid? DocumentId = null) : IRequest<IReadOnlyList<VectorSearchResult>>;
