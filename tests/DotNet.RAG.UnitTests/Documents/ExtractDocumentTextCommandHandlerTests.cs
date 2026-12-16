using DotNet.RAG.Application.Documents.Extract;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Domain.Enums;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class ExtractDocumentTextCommandHandlerTests
{
    [Test]
    public async Task SuccessfulExtractionMarksDocumentProcessed()
    {
        var document = CreateDocument();
        var repository = new MockRepository(document);
        var textReader = new MockTextReader("hello");
        var handler = new ExtractDocumentTextCommandHandler(repository, textReader);

        var response = await handler.Handle(new ExtractDocumentTextCommand(document.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Text, Is.EqualTo("hello"));
            Assert.That(document.Status, Is.EqualTo(DocumentStatus.Processed));
            Assert.That(repository.UpdateCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void DocumentNotFoundThrows()
    {
        var handler = new ExtractDocumentTextCommandHandler(
            new MockRepository(null), new MockTextReader("unused"));

        Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public void UnsupportedFormatThrows()
    {
        var document = new Document("page.html", "text/html", 3, "documents/page.html") { };
        var handler = new ExtractDocumentTextCommandHandler(
            new MockRepository(document), new MockTextReader(null, new UnsupportedDocumentFormatException(document.ContentType)));

        Assert.ThrowsAsync<UnsupportedDocumentFormatException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(document.Id), CancellationToken.None));
    }

    [Test]
    public async Task ExtractionFailureMarksDocumentFailed()
    {
        var document = CreateDocument();
        var repository = new MockRepository(document);
        var handler = new ExtractDocumentTextCommandHandler(repository, new MockTextReader(null, new DocumentTextExtractionException("Extraction failed")));

        Assert.ThrowsAsync<DocumentTextExtractionException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(document.Id), CancellationToken.None));
        Assert.That(document.Status, Is.EqualTo(DocumentStatus.Failed));
    }

    [Test]
    public void CancellationMarksDocumentFailed()
    {
        var document = CreateDocument();
        var repository = new MockRepository(document);
        var handler = new ExtractDocumentTextCommandHandler(repository, new MockTextReader(null, new OperationCanceledException()));

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(document.Id), CancellationToken.None));
        Assert.That(document.Status, Is.EqualTo(DocumentStatus.Failed));
    }

    private static Document CreateDocument() =>
        new("guide.txt", "text/plain", 3, "documents/guide.txt");

    private sealed class MockRepository(Document? document) : IDocumentRepository
    {
        public int UpdateCount { get; private set; }
        public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(document);
        public Task AddAsync(Document document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Document document, CancellationToken cancellationToken = default)
        {
            UpdateCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class MockTextReader(string? text, Exception? exception = null) : IDocumentTextReader
    {
        public Task<string> ReadAsync(Document document, CancellationToken cancellationToken = default) =>
            exception is not null ? throw exception : text is null ? throw new DocumentTextExtractionException("Extraction failed") : Task.FromResult(text);
    }
}
