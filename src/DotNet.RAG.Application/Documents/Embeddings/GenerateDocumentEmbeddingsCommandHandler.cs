using DotNet.RAG.Application.Embeddings;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Domain.Entities;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Application.Documents.Embeddings;

public sealed class DocumentHasNoChunksException(Guid documentId)
    : InvalidOperationException($"Document '{documentId}' has no generated chunks.");

public sealed class EmbeddingGenerationException(string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException);

public sealed class GenerateDocumentEmbeddingsCommandHandler(
    IDocumentRepository documentRepository,
    IDocumentEmbeddingRepository embeddingRepository,
    IEmbeddingGenerator embeddingGenerator,
    IOptions<OpenAiEmbeddingOptions> options)
    : MediatR.IRequestHandler<GenerateDocumentEmbeddingsCommand, GenerateDocumentEmbeddingsResponse>
{
    private const int MaxTokensPerInput = 8192;
    private const int MaxTokensPerRequest = 300_000;

    public async Task<GenerateDocumentEmbeddingsResponse> Handle(
        GenerateDocumentEmbeddingsCommand request,
        CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetByIdAsync(request.DocumentId, cancellationToken)
            ?? throw new DotNet.RAG.Application.Documents.Extract.DocumentNotFoundException(request.DocumentId);

        var chunks = await embeddingRepository.GetChunksAsync(document.Id, cancellationToken);
        if (chunks.Count == 0)
            throw new DocumentHasNoChunksException(document.Id);

        var eligibleChunks = chunks.Where(chunk => chunk.Embedding is null).ToArray();
        var generatedCount = 0;
        foreach (var batch in CreateBatches(eligibleChunks, options.Value.Embeddings.BatchSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var texts = batch.Select(chunk => chunk.Content).ToArray();
            var embeddings = await embeddingGenerator.GenerateBatchAsync(texts, cancellationToken);
            if (embeddings.Count != batch.Count)
                throw new EmbeddingGenerationException(
                    $"Embedding provider returned {embeddings.Count} vectors for {batch.Count} input chunks.");

            for (var index = 0; index < batch.Count; index++)
            {
                var embedding = embeddings[index];
                if (embedding.Count != options.Value.Embeddings.Dimensions)
                    throw new EmbeddingGenerationException(
                        $"Embedding provider returned {embedding.Count} dimensions; {options.Value.Embeddings.Dimensions} were configured.");

                batch[index].SetEmbedding(embedding);
            }

            await embeddingRepository.SaveEmbeddingsAsync(batch.ToArray(), cancellationToken);
            generatedCount += batch.Count;
        }

        return new GenerateDocumentEmbeddingsResponse(
            document.Id,
            chunks.Count,
            generatedCount,
            chunks.Count - eligibleChunks.Length);
    }

    private static IEnumerable<IReadOnlyList<DocumentChunk>> CreateBatches(
        IReadOnlyList<DocumentChunk> chunks,
        int maxBatchSize)
    {
        var batch = new List<DocumentChunk>(maxBatchSize);
        var tokenCount = 0;
        foreach (var chunk in chunks)
        {
            if (chunk.TokenCount > MaxTokensPerInput)
                throw new EmbeddingGenerationException(
                    $"Chunk {chunk.ChunkIndex} has {chunk.TokenCount} tokens; OpenAI allows at most {MaxTokensPerInput} per input.");

            if (batch.Count > 0 &&
                (batch.Count == maxBatchSize || tokenCount + chunk.TokenCount > MaxTokensPerRequest))
            {
                yield return batch;
                batch = new List<DocumentChunk>(maxBatchSize);
                tokenCount = 0;
            }

            batch.Add(chunk);
            tokenCount += chunk.TokenCount;
        }

        if (batch.Count > 0)
            yield return batch;
    }
}
