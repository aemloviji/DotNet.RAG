using System.ClientModel;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Documents.Embeddings;
using DotNet.RAG.Application.Embeddings;
using Microsoft.Extensions.Options;
using OpenAI.Embeddings;

namespace DotNet.RAG.Infrastructure.Embeddings;

public sealed class OpenAIEmbeddingGenerator(
    EmbeddingClient client,
    IOptions<OpenAiEmbeddingOptions> options) : IEmbeddingGenerator
{
    public async Task<IReadOnlyList<float>> GenerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        var embeddings = await GenerateBatchAsync([text], cancellationToken);
        return embeddings[0];
    }

    public async Task<IReadOnlyList<IReadOnlyList<float>>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(texts);
        if (texts.Count == 0)
            return [];
        if (texts.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Embedding input texts must not be empty.", nameof(texts));

        try
        {
            var result = await client.GenerateEmbeddingsAsync(
                texts,
                new EmbeddingGenerationOptions { Dimensions = options.Value.Embeddings.Dimensions },
                cancellationToken);

            var results = result.Value
                .OrderBy(embedding => embedding.Index)
                .ToArray();

            if (results.Length != texts.Count ||
                results.Where((embedding, index) => embedding.Index != index).Any())
                throw new EmbeddingGenerationException(
                    $"OpenAI returned an incomplete or unordered embedding result for {texts.Count} inputs.");

            return results
                .Select(embedding => (IReadOnlyList<float>)embedding.ToFloats().ToArray())
                .ToArray();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ClientResultException exception)
        {
            throw new EmbeddingGenerationException("The OpenAI embeddings request failed.", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new EmbeddingGenerationException("The OpenAI embeddings service could not be reached.", exception);
        }
    }
}
