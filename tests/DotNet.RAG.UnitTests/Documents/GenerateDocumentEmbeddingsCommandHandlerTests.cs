using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Documents.Embeddings;
using DotNet.RAG.Application.Embeddings;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Domain.Entities;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class GenerateDocumentEmbeddingsCommandHandlerTests
{
    [Test]
    public async Task ProcessesInConfiguredBatchesAndPersistsEachBatch()
    {
        var document = CreateDocument();
        var chunks = CreateChunks(document.Id, 5);
        var embeddingRepository = new MockEmbeddingRepository(chunks);
        var generator = new MockEmbeddingGenerator();
        var handler = CreateHandler(document, embeddingRepository, generator, batchSize: 2);

        var response = await handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.ChunksProcessed, Is.EqualTo(5));
            Assert.That(response.EmbeddingsGenerated, Is.EqualTo(5));
            Assert.That(response.ChunksSkipped, Is.Zero);
            Assert.That(generator.BatchSizes, Is.EqualTo(new[] { 2, 2, 1 }));
            Assert.That(embeddingRepository.SavedBatchSizes, Is.EqualTo(new[] { 2, 2, 1 }));
            Assert.That(chunks.All(chunk => chunk.Embedding?.Length == 3), Is.True);
        });
    }

    [Test]
    public async Task RequestTokenLimitFurtherSplitsConfiguredBatchSize()
    {
        var document = CreateDocument();
        var chunks = CreateChunks(document.Id, 38, tokenCount: 8192);

        var generator = new MockEmbeddingGenerator();
        var handler = CreateHandler(document, new MockEmbeddingRepository(chunks), generator, batchSize: 50);

        await handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None);

        Assert.That(generator.BatchSizes, Is.EqualTo(new[] { 36, 2 }));
    }

    [Test]
    public void InputExceedingOpenAiTokenLimitFailsBeforeCallingProvider()
    {
        var document = CreateDocument();
        var chunk = new DocumentChunk(document.Id, "long chunk", 0, 8193, 0, 10);
        var generator = new MockEmbeddingGenerator();
        var handler = CreateHandler(document, new MockEmbeddingRepository([chunk]), generator);

        Assert.ThrowsAsync<EmbeddingGenerationException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None));
        Assert.That(generator.BatchSizes, Is.Empty);
    }

    [Test]
    public async Task ExistingEmbeddingsAreSkipped()
    {
        var document = CreateDocument();
        var chunks = CreateChunks(document.Id, 3);
        chunks[1].SetEmbedding([0.1f, 0.2f, 0.3f]);
        var embeddingRepository = new MockEmbeddingRepository(chunks);
        var generator = new MockEmbeddingGenerator();
        var handler = CreateHandler(document, embeddingRepository, generator, batchSize: 2);

        var response = await handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.ChunksProcessed, Is.EqualTo(3));
            Assert.That(response.EmbeddingsGenerated, Is.EqualTo(2));
            Assert.That(response.ChunksSkipped, Is.EqualTo(1));
            Assert.That(generator.BatchSizes, Is.EqualTo(new[] { 2 }));
        });
    }

    [Test]
    public void MissingDocumentThrowsNotFound()
    {
        var handler = CreateHandler(null);

        Assert.ThrowsAsync<DotNet.RAG.Application.Documents.Extract.DocumentNotFoundException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public void DocumentWithoutChunksIsRejected()
    {
        var handler = CreateHandler(CreateDocument(), new MockEmbeddingRepository([]));

        Assert.ThrowsAsync<DocumentHasNoChunksException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public async Task LaterBatchFailureDoesNotRepeatEarlierPersistedBatches()
    {
        var document = CreateDocument();
        var chunks = CreateChunks(document.Id, 5);
        var embeddingRepository = new MockEmbeddingRepository(chunks) { FailOnSaveNumber = 2 };
        var generator = new MockEmbeddingGenerator();
        var handler = CreateHandler(document, embeddingRepository, generator, batchSize: 2);

        Assert.ThrowsAsync<IOException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(generator.BatchSizes, Is.EqualTo(new[] { 2, 2 }));
            Assert.That(embeddingRepository.SavedBatchSizes, Is.EqualTo(new[] { 2 }));
        });
    }

    [Test]
    public void ProviderFailureIsPropagatedAndNotPersisted()
    {
        var document = CreateDocument();
        var repository = new MockEmbeddingRepository(CreateChunks(document.Id, 2));
        var generator = new MockEmbeddingGenerator { Exception = new InvalidOperationException("provider error") };
        var handler = CreateHandler(document, repository, generator);

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None));
        Assert.That(repository.SavedBatchSizes, Is.Empty);
    }

    [Test]
    public void WrongVectorDimensionsAreRejectedBeforePersistence()
    {
        var document = CreateDocument();
        var repository = new MockEmbeddingRepository(CreateChunks(document.Id, 1));
        var generator = new MockEmbeddingGenerator { EmbeddingSize = 2 };
        var handler = CreateHandler(document, repository, generator);

        Assert.ThrowsAsync<EmbeddingGenerationException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None));
        Assert.That(repository.SavedBatchSizes, Is.Empty);
    }

    [Test]
    public void CancellationIsPropagated()
    {
        var document = CreateDocument();
        var repository = new MockEmbeddingRepository(CreateChunks(document.Id, 1));
        var generator = new MockEmbeddingGenerator { Exception = new OperationCanceledException() };
        var handler = CreateHandler(document, repository, generator);

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.Handle(new GenerateDocumentEmbeddingsCommand(document.Id), CancellationToken.None));
        Assert.That(repository.SavedBatchSizes, Is.Empty);
    }

    private static GenerateDocumentEmbeddingsCommandHandler CreateHandler(
        Document? document,
        MockEmbeddingRepository? embeddingRepository = null,
        MockEmbeddingGenerator? generator = null,
        int batchSize = 50) =>
        new(
            new MockDocumentRepository(document),
            embeddingRepository ?? new MockEmbeddingRepository([]),
            generator ?? new MockEmbeddingGenerator(),
            Options.Create(new OpenAiEmbeddingOptions
            {
                Embeddings = new OpenAiEmbeddingOptions.EmbeddingsOptions
                {
                    Dimensions = 3,
                    BatchSize = batchSize
                }
            }));

    private static Document CreateDocument() =>
        new("guide.txt", "text/plain", 10, $"docs/{Guid.NewGuid():N}.txt");

    private static List<DocumentChunk> CreateChunks(Guid documentId, int count, int tokenCount = 2) =>
        Enumerable.Range(0, count)
            .Select(index => new DocumentChunk(documentId, $"chunk {index}", index, tokenCount, index * 8, index * 8 + 7))
            .ToList();

    private sealed class MockDocumentRepository(Document? document) : IDocumentRepository
    {
        public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(document);
        public Task AddAsync(Document document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Document document, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class MockEmbeddingRepository(IReadOnlyList<DocumentChunk> chunks) : IDocumentEmbeddingRepository
    {
        public int FailOnSaveNumber { get; init; }
        public List<int> SavedBatchSizes { get; } = [];

        public Task<IReadOnlyList<DocumentChunk>> GetChunksAsync(Guid documentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(chunks);

        public Task SaveEmbeddingsAsync(IReadOnlyCollection<DocumentChunk> batch, CancellationToken cancellationToken = default)
        {
            if (SavedBatchSizes.Count + 1 == FailOnSaveNumber)
                return Task.FromException(new IOException("database error"));

            SavedBatchSizes.Add(batch.Count);
            return Task.CompletedTask;
        }
    }

    private sealed class MockEmbeddingGenerator : IEmbeddingGenerator
    {
        public int EmbeddingSize { get; init; } = 3;
        public Exception? Exception { get; init; }
        public List<int> BatchSizes { get; } = [];

        public async Task<IReadOnlyList<float>> GenerateAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            var result = await GenerateBatchAsync([text], cancellationToken);
            return result[0];
        }

        public Task<IReadOnlyList<IReadOnlyList<float>>> GenerateBatchAsync(
            IReadOnlyList<string> texts,
            CancellationToken cancellationToken = default)
        {
            BatchSizes.Add(texts.Count);
            if (Exception is not null)
                return Task.FromException<IReadOnlyList<IReadOnlyList<float>>>(Exception);

            IReadOnlyList<IReadOnlyList<float>> vectors = texts
                .Select(_ => (IReadOnlyList<float>)Enumerable.Repeat(0.1f, EmbeddingSize).ToArray())
                .ToArray();
            return Task.FromResult(vectors);
        }
    }
}
