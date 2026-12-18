using DotNet.RAG.Application.Chat;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Documents.Ask;
using DotNet.RAG.Application.Embeddings;
using DotNet.RAG.Application.VectorSearch;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class AskQuestionQueryHandlerTests
{
    [Test]
    public async Task Handle_EmbedsRetrievesBuildsPromptAndPreservesSourceReferences()
    {
        var result = CreateResult();
        var embedding = new FakeEmbeddingGenerator();
        var search = new FakeVectorSearchService([result]);
        var prompt = new FakePromptBuilder([result]);
        var chat = new FakeChatCompletionService(new ChatCompletionResponse(
            "The documents state this [S1].",
            new ChatUsage(80, 12, 92)));
        var handler = CreateHandler(embedding, search, prompt, chat);
        var documentId = Guid.NewGuid();

        var response = await handler.Handle(
            new AskQuestionQuery("What is documented?", documentId, 3),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Question, Is.EqualTo("What is documented?"));
            Assert.That(response.Answer, Is.EqualTo("The documents state this [S1]."));
            Assert.That(response.Sources, Has.Count.EqualTo(1));
            Assert.That(response.Sources[0].DocumentId, Is.EqualTo(result.DocumentId));
            Assert.That(response.Sources[0].DocumentChunkId, Is.EqualTo(result.DocumentChunkId));
            Assert.That(response.Sources[0].FileName, Is.EqualTo(result.FileName));
            Assert.That(response.Sources[0].ChunkIndex, Is.EqualTo(result.ChunkIndex));
            Assert.That(response.Sources[0].Content, Is.EqualTo(result.Content));
            Assert.That(response.Sources[0].SimilarityScore, Is.EqualTo(result.SimilarityScore));
            Assert.That(response.Model, Is.EqualTo("gpt-test"));
            Assert.That(response.Usage, Is.EqualTo(new ChatUsage(80, 12, 92)));
            Assert.That(embedding.ReceivedText, Is.EqualTo("What is documented?"));
            Assert.That(search.ReceivedTopK, Is.EqualTo(3));
            Assert.That(search.ReceivedDocumentId, Is.EqualTo(documentId));
            Assert.That(prompt.BuildCallCount, Is.EqualTo(1));
            Assert.That(chat.Request, Is.Not.Null);
        });
    }

    [Test]
    public void Handle_RejectsEmptyQuestion()
    {
        var handler = CreateHandler();

        Assert.ThrowsAsync<RagQueryValidationException>(() =>
            handler.Handle(new AskQuestionQuery("  "), CancellationToken.None));
    }

    [Test]
    public void Handle_RejectsQuestionOverConfiguredMaximum()
    {
        var handler = CreateHandler(maxQuestionCharacters: 4);

        Assert.ThrowsAsync<RagQueryValidationException>(() =>
            handler.Handle(new AskQuestionQuery("12345"), CancellationToken.None));
    }

    [TestCase(0)]
    [TestCase(21)]
    public void Handle_RejectsTopKOutsideConfiguration(int topK)
    {
        var handler = CreateHandler();

        Assert.ThrowsAsync<RagQueryValidationException>(() =>
            handler.Handle(new AskQuestionQuery("question", TopK: topK), CancellationToken.None));
    }

    [Test]
    public async Task Handle_ReturnsInsufficientContextWithoutCallingChatWhenSearchIsEmpty()
    {
        var chat = new FakeChatCompletionService();
        var prompt = new FakePromptBuilder([]);
        var handler = CreateHandler(
            search: new FakeVectorSearchService([]),
            prompt: prompt,
            chat: chat);

        var response = await handler.Handle(
            new AskQuestionQuery("unanswered question"),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Sources, Is.Empty);
            Assert.That(response.Answer, Does.Contain("don't have enough information"));
            Assert.That(response.Usage, Is.Null);
            Assert.That(prompt.BuildCallCount, Is.Zero);
            Assert.That(chat.CallCount, Is.Zero);
        });
    }

    [Test]
    public async Task Handle_DoesNotCallChatWhenThresholdRemovesAllResults()
    {
        var chat = new FakeChatCompletionService();
        var handler = CreateHandler(
            search: new FakeVectorSearchService([CreateResult(similarity: 0.3)]),
            chat: chat,
            minimumSimilarity: 0.5);

        var response = await handler.Handle(
            new AskQuestionQuery("question"),
            CancellationToken.None);

        Assert.That(response.Sources, Is.Empty);
        Assert.That(chat.CallCount, Is.Zero);
    }

    [Test]
    public async Task Handle_DoesNotCallChatWhenNoSourceFitsContextBudget()
    {
        var chat = new FakeChatCompletionService();
        var handler = CreateHandler(
            search: new FakeVectorSearchService([CreateResult()]),
            prompt: new FakePromptBuilder([]),
            chat: chat);

        var response = await handler.Handle(
            new AskQuestionQuery("question"),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Sources, Is.Empty);
            Assert.That(response.Answer, Does.Contain("don't have enough information"));
            Assert.That(chat.CallCount, Is.Zero);
        });
    }

    [Test]
    public async Task Handle_WrapsEmbeddingFailure()
    {
        var handler = CreateHandler(embedding: new FakeEmbeddingGenerator
        {
            Exception = new InvalidOperationException("embedding failed")
        });

        Assert.ThrowsAsync<RagProviderException>(() =>
            handler.Handle(new AskQuestionQuery("question"), CancellationToken.None));
    }

    [Test]
    public async Task Handle_PropagatesChatFailure()
    {
        var handler = CreateHandler(
            search: new FakeVectorSearchService([CreateResult()]),
            chat: new FakeChatCompletionService
            {
                Exception = new ChatCompletionException("chat failed")
            });

        Assert.ThrowsAsync<ChatCompletionException>(() =>
            handler.Handle(new AskQuestionQuery("question"), CancellationToken.None));
    }

    [Test]
    public void Handle_RejectsMissingQueryEmbedding()
    {
        var handler = CreateHandler(embedding: new FakeEmbeddingGenerator { Embedding = [] });

        Assert.ThrowsAsync<RagProviderException>(() =>
            handler.Handle(new AskQuestionQuery("question"), CancellationToken.None));
    }

    [Test]
    public void Handle_RejectsQueryEmbeddingWithUnexpectedDimensions()
    {
        var handler = CreateHandler(embedding: new FakeEmbeddingGenerator
        {
            Embedding = [0.1f]
        });

        Assert.ThrowsAsync<RagProviderException>(() =>
            handler.Handle(new AskQuestionQuery("question"), CancellationToken.None));
    }

    [Test]
    public void Handle_PropagatesCancellationBeforeStartingWork()
    {
        var embedding = new FakeEmbeddingGenerator();
        var handler = CreateHandler(embedding: embedding);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.Handle(new AskQuestionQuery("question"), cancellation.Token));
        Assert.That(embedding.CallCount, Is.Zero);
    }

    private static AskQuestionQueryHandler CreateHandler(
        FakeEmbeddingGenerator? embedding = null,
        FakeVectorSearchService? search = null,
        FakePromptBuilder? prompt = null,
        FakeChatCompletionService? chat = null,
        int maxQuestionCharacters = 4000,
        double? minimumSimilarity = null) =>
        new(
            embedding ?? new FakeEmbeddingGenerator(),
            search ?? new FakeVectorSearchService([CreateResult()]),
            prompt ?? new FakePromptBuilder([CreateResult()]),
            chat ?? new FakeChatCompletionService(new ChatCompletionResponse("answer", null)),
            Options.Create(new OpenAiEmbeddingOptions
            {
                Embeddings = new OpenAiEmbeddingOptions.EmbeddingsOptions { Dimensions = 2 }
            }),
            Options.Create(new VectorSearchOptions { DefaultTopK = 5, MaxTopK = 20 }),
            Options.Create(new RagOptions
            {
                MaxQuestionCharacters = maxQuestionCharacters,
                MaxContextTokens = 8000,
                MinimumSimilarityScore = minimumSimilarity
            }),
            Options.Create(new OpenAiChatOptions { Model = "gpt-test", MaxOutputTokens = 100 }));

    private static VectorSearchResult CreateResult(double similarity = 0.9) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "guide.pdf", "relevant content", 4, 1 - similarity, similarity);

    private sealed class FakeEmbeddingGenerator : IEmbeddingGenerator
    {
        public IReadOnlyList<float> Embedding { get; init; } = [0.1f, 0.2f];
        public Exception? Exception { get; init; }
        public string? ReceivedText { get; private set; }
        public int CallCount { get; private set; }

        public Task<IReadOnlyList<float>> GenerateAsync(string text, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            ReceivedText = text;
            return Exception is null
                ? Task.FromResult(Embedding)
                : Task.FromException<IReadOnlyList<float>>(Exception);
        }

        public Task<IReadOnlyList<IReadOnlyList<float>>> GenerateBatchAsync(
            IReadOnlyList<string> texts,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class FakeVectorSearchService(IReadOnlyList<VectorSearchResult> results) : IVectorSearchService
    {
        public int ReceivedTopK { get; private set; }
        public Guid? ReceivedDocumentId { get; private set; }

        public Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
            IReadOnlyList<float> queryEmbedding,
            int topK,
            Guid? documentId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ReceivedTopK = topK;
            ReceivedDocumentId = documentId;
            return Task.FromResult(results);
        }
    }

    private sealed class FakePromptBuilder(IReadOnlyList<VectorSearchResult> included) : IRagPromptBuilder
    {
        public int BuildCallCount { get; private set; }

        public RagPrompt Build(
            string question,
            IReadOnlyList<VectorSearchResult> candidates,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BuildCallCount++;
            return new RagPrompt("system", question, included);
        }
    }

    private sealed class FakeChatCompletionService(ChatCompletionResponse? response = null) : IChatCompletionService
    {
        public Exception? Exception { get; init; }
        public ChatCompletionRequest? Request { get; private set; }
        public int CallCount { get; private set; }

        public Task<ChatCompletionResponse> CompleteAsync(
            ChatCompletionRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            Request = request;
            return Exception is null
                ? Task.FromResult(response ?? new ChatCompletionResponse("answer", null))
                : Task.FromException<ChatCompletionResponse>(Exception);
        }
    }
}
