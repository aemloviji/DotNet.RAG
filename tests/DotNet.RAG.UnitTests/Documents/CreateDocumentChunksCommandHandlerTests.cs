using DotNet.RAG.Application.Chunking;
using DotNet.RAG.Application.Documents.Chunk;
using DotNet.RAG.Application.Documents.Extract;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Domain.Enums;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class CreateDocumentChunksCommandHandlerTests
{
    [Test]
    public void MissingDocumentThrowsNotFound()
    {
        var handler = CreateHandler(null);
        Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            handler.Handle(new CreateDocumentChunksCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public void UnprocessedDocumentIsRejectedBeforeTextRead()
    {
        var reader = new MockTextReader("text");
        var handler = CreateHandler(new Document("guide.txt", "text/plain", 10, "docs/guide.txt"), reader: reader);

        Assert.ThrowsAsync<DocumentNotProcessedException>(() =>
            handler.Handle(new CreateDocumentChunksCommand(Guid.NewGuid()), CancellationToken.None));
        Assert.That(reader.ReadCount, Is.Zero);
    }

    [Test]
    public async Task ProcessedDocumentCreatesAndPersistsChunks()
    {
        var document = CreateProcessedDocument();
        var repository = new MockChunkRepository();
        var handler = CreateHandler(document, chunks: repository);

        var response = await handler.Handle(new CreateDocumentChunksCommand(document.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.DocumentId, Is.EqualTo(document.Id));
            Assert.That(response.Chunks, Has.Count.EqualTo(1));
            Assert.That(repository.Chunks, Has.Count.EqualTo(1));
            Assert.That(repository.Chunks.Single().Embedding, Is.Null);
        });
    }

    [Test]
    public async Task RepeatedExecutionReplacesPriorChunks()
    {
        var document = CreateProcessedDocument();
        var repository = new MockChunkRepository();
        var handler = CreateHandler(document, chunks: repository);
        await handler.Handle(new CreateDocumentChunksCommand(document.Id), CancellationToken.None);
        var firstId = repository.Chunks.Single().Id;

        await handler.Handle(new CreateDocumentChunksCommand(document.Id), CancellationToken.None);

        Assert.That(repository.Chunks, Has.Count.EqualTo(1));
        Assert.That(repository.Chunks.Single().Id, Is.Not.EqualTo(firstId));
    }

    [Test]
    public void PersistenceFailureIsPropagated()
    {
        var handler = CreateHandler(CreateProcessedDocument(), chunks: new MockChunkRepository(new IOException("write failed")));

        Assert.ThrowsAsync<IOException>(() =>
            handler.Handle(new CreateDocumentChunksCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public void CancellationIsPropagatedFromTextReader()
    {
        var handler = CreateHandler(CreateProcessedDocument(), reader: new MockTextReader(null, new OperationCanceledException()));

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.Handle(new CreateDocumentChunksCommand(Guid.NewGuid()), CancellationToken.None));
    }

    private static CreateDocumentChunksCommandHandler CreateHandler(
        Document? document,
        MockTextReader? reader = null,
        MockChunkRepository? chunks = null) =>
        new(
            new MockDocumentRepository(document),
            reader ?? new MockTextReader("sample text"),
            new SingleChunker(),
            chunks ?? new MockChunkRepository(),
            Options.Create(new TextChunkingOptions()));

    private static Document CreateProcessedDocument()
    {
        var document = new Document("guide.txt", "text/plain", 10, "docs/guide.txt");
        document.MarkProcessing();
        document.MarkProcessed();
        return document;
    }

    private sealed class MockDocumentRepository(Document? document) : IDocumentRepository
    {
        public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(document);
        public Task AddAsync(Document document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Document document, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class MockTextReader(string? text, Exception? exception = null) : IDocumentTextReader
    {
        public int ReadCount { get; private set; }

        public Task<string> ReadAsync(Document document, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return exception is not null
                ? Task.FromException<string>(exception)
                : Task.FromResult(text ?? string.Empty);
        }
    }

    private sealed class SingleChunker : ITextChunker
    {
        public IReadOnlyList<TextChunk> Chunk(Guid documentId, string text, TextChunkingOptions options) =>
            [new TextChunk(documentId, 0, text, 2, 0, text.Length)];
    }

    private sealed class MockChunkRepository(Exception? exception = null) : IDocumentChunkRepository
    {
        public IReadOnlyCollection<DocumentChunk> Chunks { get; private set; } = [];

        public Task ReplaceAsync(Guid documentId, IReadOnlyCollection<DocumentChunk> chunks, CancellationToken cancellationToken = default)
        {
            if (exception is not null)
                return Task.FromException(exception);

            Chunks = chunks.ToArray();
            return Task.CompletedTask;
        }
    }
}
