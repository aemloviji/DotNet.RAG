using DotNet.RAG.Application.Chat;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Embeddings;
using DotNet.RAG.Application.VectorSearch;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Application.Documents.Ask;

public sealed class AskQuestionQueryHandler(
    IEmbeddingGenerator embeddingGenerator,
    IVectorSearchService vectorSearchService,
    IRagPromptBuilder promptBuilder,
    IChatCompletionService chatCompletionService,
    IOptions<OpenAiEmbeddingOptions> embeddingOptions,
    IOptions<VectorSearchOptions> searchOptions,
    IOptions<RagOptions> ragOptions,
    IOptions<OpenAiChatOptions> chatOptions)
    : MediatR.IRequestHandler<AskQuestionQuery, AskQuestionResponse>
{
    private const string NoContextAnswer =
        "I don't have enough information in the indexed documents to answer this question.";

    public async Task<AskQuestionResponse> Handle(
        AskQuestionQuery request,
        CancellationToken cancellationToken)
    {
        var question = request.Question;
        if (string.IsNullOrWhiteSpace(question))
            throw new RagQueryValidationException(nameof(request.Question), "Question is required.");
        if (question.Length > ragOptions.Value.MaxQuestionCharacters)
            throw new RagQueryValidationException(
                nameof(request.Question),
                $"Question cannot exceed {ragOptions.Value.MaxQuestionCharacters} characters.");
        if (request.DocumentId == Guid.Empty)
            throw new RagQueryValidationException(nameof(request.DocumentId), "Document ID cannot be empty.");

        var topK = request.TopK ?? searchOptions.Value.DefaultTopK;
        if (topK < 1 || topK > searchOptions.Value.MaxTopK)
            throw new RagQueryValidationException(
                nameof(request.TopK),
                $"TopK must be between 1 and {searchOptions.Value.MaxTopK}.");

        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<float> queryEmbedding;
        try
        {
            queryEmbedding = await embeddingGenerator.GenerateAsync(question, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new RagProviderException("Query embedding generation failed.", exception);
        }

        if (queryEmbedding.Count == 0 || queryEmbedding.Any(value => !float.IsFinite(value)))
            throw new RagProviderException("Query embedding provider returned an invalid vector.");
        if (queryEmbedding.Count != embeddingOptions.Value.Embeddings.Dimensions)
            throw new RagProviderException(
                $"Query embedding provider returned {queryEmbedding.Count} dimensions; " +
                $"{embeddingOptions.Value.Embeddings.Dimensions} are configured.");

        var candidates = await vectorSearchService.SearchAsync(
            queryEmbedding,
            topK,
            request.DocumentId,
            cancellationToken);

        var minimumSimilarity = ragOptions.Value.MinimumSimilarityScore;
        if (minimumSimilarity is not null)
            candidates = candidates.Where(result => result.SimilarityScore >= minimumSimilarity).ToArray();

        if (candidates.Count == 0)
            return new AskQuestionResponse(question, NoContextAnswer, [], chatOptions.Value.Model, null);

        var prompt = promptBuilder.Build(question, candidates, cancellationToken);
        if (prompt.IncludedSources.Count == 0)
            return new AskQuestionResponse(question, NoContextAnswer, [], chatOptions.Value.Model, null);

        ChatCompletionResponse completion;
        try
        {
            completion = await chatCompletionService.CompleteAsync(
                new ChatCompletionRequest(prompt.SystemMessage, prompt.UserMessage),
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ChatCompletionException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new RagProviderException("Chat completion failed.", exception);
        }

        if (string.IsNullOrWhiteSpace(completion.Text))
            throw new RagProviderException("Chat completion provider returned an empty answer.");

        return new AskQuestionResponse(
            question,
            completion.Text,
            prompt.IncludedSources.Select(source => new SourceReference(
                source.DocumentId,
                source.DocumentChunkId,
                source.FileName,
                source.ChunkIndex,
                source.Content,
                source.SimilarityScore)).ToArray(),
            chatOptions.Value.Model,
            completion.Usage);
    }
}
