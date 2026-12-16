using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Domain.Enums;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Domain;

[TestFixture]
public sealed class DocumentTests
{
    [Test]
    public void Constructor_InitializesDocumentWithUploadedStatusAndUtcTimestamps()
    {
        var document = new Document("guide.pdf", "application/pdf", 1024, "documents/guide.pdf");

        Assert.Multiple(() =>
        {
            Assert.That(document.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(document.FileName, Is.EqualTo("guide.pdf"));
            Assert.That(document.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(document.FileSize, Is.EqualTo(1024));
            Assert.That(document.Status, Is.EqualTo(DocumentStatus.Uploaded));
            Assert.That(document.CreatedAt.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(document.UpdatedAt, Is.EqualTo(document.CreatedAt));
        });
    }

    [Test]
    public void AddChunk_AssociatesChunkWithDocumentAndMaintainsCollection()
    {
        var document = new Document("guide.pdf", "application/pdf", 1024, "documents/guide.pdf");
        var chunk = document.AddChunk("Initial content", 0, 2, 0, 15);

        Assert.Multiple(() =>
        {
            Assert.That(chunk.DocumentId, Is.EqualTo(document.Id));
            Assert.That(document.Chunks, Contains.Item(chunk));
            Assert.That(chunk.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(chunk.Embedding, Is.Null);
        });
    }

    [Test]
    public void Chunk_CopiesProvidedEmbedding()
    {
        var source = new[] { 0.1f, 0.2f };
        var chunk = new DocumentChunk(Guid.NewGuid(), "content", 0, 1, 0, 7, source);
        source[0] = 9f;

        Assert.That(chunk.Embedding, Is.EqualTo(new[] { 0.1f, 0.2f }));
    }
}
