using DotNet.RAG.Application.Documents.Extract;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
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
        var storage = new MockStorage(new MemoryStream("hello"u8.ToArray()));
        var extractor = new MockExtractor("hello");
        var handler = new ExtractDocumentTextCommandHandler(repository, storage, new DocumentTextExtractorSelector([extractor]));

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
            new MockRepository(null), new MockStorage(new MemoryStream()),
            new DocumentTextExtractorSelector([]));

        Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public void UnsupportedFormatThrows()
    {
        var document = new Document("page.html", "text/html", 3, "documents/page.html") { };
        var handler = new ExtractDocumentTextCommandHandler(
            new MockRepository(document), new MockStorage(new MemoryStream()),
            new DocumentTextExtractorSelector([]));

        Assert.ThrowsAsync<UnsupportedDocumentFormatException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(document.Id), CancellationToken.None));
    }

    [Test]
    public async Task ExtractionFailureMarksDocumentFailed()
    {
        var document = CreateDocument();
        var repository = new MockRepository(document);
        var storage = new MockStorage(new MemoryStream([1]));
        var extractor = new MockExtractor(null);
        var handler = new ExtractDocumentTextCommandHandler(repository, storage, new DocumentTextExtractorSelector([extractor]));

        Assert.ThrowsAsync<DocumentTextExtractionException>(() =>
            handler.Handle(new ExtractDocumentTextCommand(document.Id), CancellationToken.None));
        Assert.That(document.Status, Is.EqualTo(DocumentStatus.Failed));
    }

    [Test]
    public void CancellationMarksDocumentFailed()
    {
        var document = CreateDocument();
        var repository = new MockRepository(document);
        var storage = new MockStorage(new MemoryStream([1]), cancellationRequested: true);
        var extractor = new MockExtractor("unused");
        var handler = new ExtractDocumentTextCommandHandler(repository, storage, new DocumentTextExtractorSelector([extractor]));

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

    private sealed class MockStorage(Stream stream, bool cancellationRequested = false) : IDocumentStorageService
    {
        public Task<string> UploadAsync(Stream content, string originalFileName, string contentType, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Stream> DownloadAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            if (cancellationRequested) throw new OperationCanceledException();
            return Task.FromResult(stream);
        }
    }

    private sealed class MockExtractor(string? text) : IDocumentTextExtractor
    {
        public bool Supports(string contentType, string fileName) => true;
        public Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken = default) =>
            text is null
                ? throw new DocumentTextExtractionException("Extraction failed")
                : Task.FromResult(text);
    }
}
