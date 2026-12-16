using DotNet.RAG.Application.Documents.Upload;
using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Domain.Entities;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class UploadDocumentCommandHandlerTests
{
    [Test]
    public async Task SuccessfulUploadCreatesDocumentAndReturnsResponse()
    {
        await using var content = new MemoryStream([1, 2, 3]);
        var storage = new MockDocumentStorage();
        var repository = new MockDocumentRepository();
        var handler = new UploadDocumentCommandHandler(storage, repository);

        var response = await handler.Handle(new UploadDocumentCommand(content, "guide.pdf", "application/pdf", content.Length), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(response.FileName, Is.EqualTo("guide.pdf"));
            Assert.That(storage.UploadCount, Is.EqualTo(1));
            Assert.That(repository.AddCount, Is.EqualTo(1));
            Assert.That(repository.LastDocument!.Status.ToString(), Is.EqualTo("Uploaded"));
        });
    }

    [Test]
    public async Task DatabaseFailureDeletesUploadedBlob()
    {
        await using var content = new MemoryStream([1, 2, 3]);
        var storage = new MockDocumentStorage();
        var repository = new MockDocumentRepository { ThrowOnAdd = true };
        var handler = new UploadDocumentCommandHandler(storage, repository);

        Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(
            new UploadDocumentCommand(content, "guide.pdf", "application/pdf", content.Length),
            CancellationToken.None));
        Assert.That(storage.DeleteCount, Is.EqualTo(1));
    }

    [Test]
    public async Task StorageFailureDoesNotPersistDocument()
    {
        await using var content = new MemoryStream([1, 2, 3]);
        var storage = new MockDocumentStorage { ThrowOnUpload = true };
        var repository = new MockDocumentRepository();
        var handler = new UploadDocumentCommandHandler(storage, repository);

        Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(
            new UploadDocumentCommand(content, "guide.pdf", "application/pdf", content.Length),
            CancellationToken.None));
        Assert.That(repository.AddCount, Is.Zero);
    }

    private sealed class MockDocumentStorage : IDocumentStorageService
    {
        public int UploadCount { get; private set; }
        public int DeleteCount { get; private set; }
        public bool ThrowOnUpload { get; init; }

        public Task<string> UploadAsync(Stream content, string originalFileName, string contentType, CancellationToken cancellationToken = default)
        {
            UploadCount++;
            if (ThrowOnUpload) throw new InvalidOperationException("Storage failed");
            return Task.FromResult($"documents/{Guid.NewGuid():N}.pdf");
        }

        public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            DeleteCount++;
            return Task.CompletedTask;
        }

        public Task<Stream> DownloadAsync(string storagePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class MockDocumentRepository : IDocumentRepository
    {
        public int AddCount { get; private set; }
        public bool ThrowOnAdd { get; init; }
        public Document? LastDocument { get; private set; }

        public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Document?>(null);

        public Task AddAsync(Document document, CancellationToken cancellationToken = default)
        {
            AddCount++;
            if (ThrowOnAdd) throw new InvalidOperationException("Database failed");
            LastDocument = document;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Document document, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
