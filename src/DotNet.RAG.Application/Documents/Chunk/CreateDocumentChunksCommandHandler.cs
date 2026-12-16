using DotNet.RAG.Application.Chunking;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Domain.Enums;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Application.Documents.Chunk;

public sealed class DocumentNotProcessedException(Guid documentId, DocumentStatus status)
    : InvalidOperationException($"Document '{documentId}' has status '{status}' and must be Processed before chunking.");

public sealed class CreateDocumentChunksCommandHandler(
    IDocumentRepository documentRepository,
    IDocumentTextReader textReader,
    ITextChunker textChunker,
    IDocumentChunkRepository chunkRepository,
    IOptions<TextChunkingOptions> options)
    : MediatR.IRequestHandler<CreateDocumentChunksCommand, CreateDocumentChunksResponse>
{
    public async Task<CreateDocumentChunksResponse> Handle(
        CreateDocumentChunksCommand request,
        CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetByIdAsync(request.DocumentId, cancellationToken)
            ?? throw new DotNet.RAG.Application.Documents.Extract.DocumentNotFoundException(request.DocumentId);

        if (document.Status != DocumentStatus.Processed)
            throw new DocumentNotProcessedException(document.Id, document.Status);

        var text = await textReader.ReadAsync(document, cancellationToken);
        var chunks = textChunker.Chunk(document.Id, text, options.Value);
        var entities = chunks
            .Select(chunk => new DocumentChunk(
                chunk.DocumentId,
                chunk.Content,
                chunk.ChunkIndex,
                chunk.TokenCount,
                chunk.StartOffset,
                chunk.EndOffset))
            .ToArray();

        await chunkRepository.ReplaceAsync(document.Id, entities, cancellationToken);
        return new CreateDocumentChunksResponse(document.Id, chunks);
    }
}
