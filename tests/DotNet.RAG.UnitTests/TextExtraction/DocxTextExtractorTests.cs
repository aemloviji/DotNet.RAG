using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using DotNet.RAG.Infrastructure.TextExtraction;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.TextExtraction;

[TestFixture]
public sealed class DocxTextExtractorTests
{
    [Test]
    public async Task ExtractsParagraphsAndTableText()
    {
        await using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new DocumentFormat.OpenXml.Wordprocessing.Document(
                new Body(
                    new DocumentFormat.OpenXml.Wordprocessing.Paragraph(
                        new Run(new Text("First paragraph"))),
                    new DocumentFormat.OpenXml.Wordprocessing.Table(
                        new TableRow(new TableCell(new DocumentFormat.OpenXml.Wordprocessing.Paragraph(
                            new Run(new Text("Table value")))))),
                    new DocumentFormat.OpenXml.Wordprocessing.Paragraph(
                        new Run(new Text("Second paragraph")))));
            main.Document.Save();
        }

        stream.Position = 0;
        var text = await new DocxTextExtractor().ExtractAsync(stream);

        Assert.That(text, Does.Contain("First paragraph"));
        Assert.That(text, Does.Contain("Table value"));
        Assert.That(text, Does.Contain("Second paragraph"));
    }

    [Test]
    public async Task EmptyDocumentReturnsEmptyText()
    {
        await using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new DocumentFormat.OpenXml.Wordprocessing.Document(new Body());
            main.Document.Save();
        }

        stream.Position = 0;
        var text = await new DocxTextExtractor().ExtractAsync(stream);
        Assert.That(text, Is.Empty);
    }
}
