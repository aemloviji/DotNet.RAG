using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Documents.Search;
using DotNet.RAG.Application.VectorSearch;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class SearchDocumentChunksQueryHandlerTests
{
    [Test]
    public async Task Handle_ReturnsRankedResultsAndPassesDocumentFilter()
    {
        var expected = new VectorSearchResult(Guid.NewGuid(), Guid.NewGuid(), "guide.pdf", "matched text", 2, 0.1, 0.9);
        var service = new FakeVectorSearchService([expected]);
        var handler = CreateHandler(service);
        var documentId = Guid.NewGuid();

        var results = await handler.Handle(
            new SearchDocumentChunksQuery([1f, 0f], TopK: 3, DocumentId: documentId),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(results, Is.EqualTo(new[] { expected }));
            Assert.That(service.ReceivedTopK, Is.EqualTo(3));
            Assert.That(service.ReceivedDocumentId, Is.EqualTo(documentId));
        });
    }

    [Test]
    public async Task Handle_ReturnsEmptyResults()
    {
        var handler = CreateHandler(new FakeVectorSearchService([]));

        var results = await handler.Handle(
            new SearchDocumentChunksQuery([1f]),
            CancellationToken.None);

        Assert.That(results, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(21)]
    public void Handle_RejectsTopKOutsideConfiguredRange(int topK)
    {
        var handler = CreateHandler(new FakeVectorSearchService([]));

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.Handle(new SearchDocumentChunksQuery([1f], topK), CancellationToken.None));
    }

    [Test]
    public void Handle_RejectsMissingOrEmptyEmbedding()
    {
        var handler = CreateHandler(new FakeVectorSearchService([]));

        Assert.Multiple(() =>
        {
            Assert.ThrowsAsync<ArgumentException>(() =>
                handler.Handle(new SearchDocumentChunksQuery(null), CancellationToken.None));
            Assert.ThrowsAsync<ArgumentException>(() =>
                handler.Handle(new SearchDocumentChunksQuery([]), CancellationToken.None));
        });
    }

    [Test]
    public void Handle_PropagatesCancellation()
    {
        var service = new FakeVectorSearchService([]);
        var handler = CreateHandler(service);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.Handle(new SearchDocumentChunksQuery([1f]), cancellation.Token));
        Assert.That(service.SearchCallCount, Is.Zero);
    }

    private static SearchDocumentChunksQueryHandler CreateHandler(FakeVectorSearchService service) =>
        new(service, Options.Create(new VectorSearchOptions { DefaultTopK = 5, MaxTopK = 20 }));

    private sealed class FakeVectorSearchService(IReadOnlyList<VectorSearchResult> results) : IVectorSearchService
    {
        public int ReceivedTopK { get; private set; }
        public Guid? ReceivedDocumentId { get; private set; }
        public int SearchCallCount { get; private set; }

        public Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
            IReadOnlyList<float> queryEmbedding,
            int topK,
            Guid? documentId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SearchCallCount++;
            ReceivedTopK = topK;
            ReceivedDocumentId = documentId;
            return Task.FromResult(results);
        }
    }
}
