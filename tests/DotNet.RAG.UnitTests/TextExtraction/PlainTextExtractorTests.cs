using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Infrastructure.TextExtraction;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.TextExtraction;

[TestFixture]
public sealed class PlainTextExtractorTests
{
    [Test]
    public async Task ExtractsUtf8AndPreservesLines()
    {
        await using var stream = new MemoryStream("hello\nworld"u8.ToArray());
        var text = await new PlainTextExtractor().ExtractAsync(stream);
        Assert.That(text, Is.EqualTo("hello\nworld"));
    }

    [Test]
    public async Task HandlesUtf8Bom()
    {
        await using var stream = new MemoryStream([0xef, 0xbb, 0xbf, 0x68, 0x69]);
        var text = await new PlainTextExtractor().ExtractAsync(stream);
        Assert.That(text, Is.EqualTo("hi"));
    }

    [Test]
    public async Task EmptyFileReturnsEmptyText()
    {
        await using var stream = new MemoryStream();
        var text = await new PlainTextExtractor().ExtractAsync(stream);
        Assert.That(text, Is.Empty);
    }

    [Test]
    public void InvalidUtf8ThrowsExtractionException()
    {
        using var stream = new MemoryStream([0xff, 0xfe, 0xfd]);
        Assert.ThrowsAsync<DocumentTextExtractionException>(async () =>
            await new PlainTextExtractor().ExtractAsync(stream));
    }
}
