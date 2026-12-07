using DocumentFormat.OpenXml.Packaging;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Infrastructure.TextExtraction;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.TextExtraction;

[TestFixture]
public sealed class PdfTextExtractorTests
{
    [Test]
    public void InvalidPdfThrowsExtractionException()
    {
        using var stream = new MemoryStream("not a pdf"u8.ToArray());
        Assert.ThrowsAsync<DocumentTextExtractionException>(async () =>
            await new PdfTextExtractor().ExtractAsync(stream));
    }
}
