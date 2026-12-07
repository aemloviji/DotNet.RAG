using DotNet.RAG.Application.Documents.Upload;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Documents;

[TestFixture]
public sealed class UploadDocumentCommandValidatorTests
{
    [TestCase("guide.pdf", "application/pdf")]
    [TestCase("manual.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [TestCase("notes.txt", "text/plain")]
    public void SupportedFilesPassValidation(string fileName, string contentType)
    {
        using var stream = new MemoryStream([1]);
        var result = new UploadDocumentCommandValidator().Validate(
            new UploadDocumentCommand(stream, fileName, contentType, 1));
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void UnsupportedExtensionFailsValidation()
    {
        using var stream = new MemoryStream([1]);
        var result = new UploadDocumentCommandValidator().Validate(
            new UploadDocumentCommand(stream, "guide.exe", "application/octet-stream", 1));
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void MissingFileFailsValidation()
    {
        var result = new UploadDocumentCommandValidator().Validate(
            new UploadDocumentCommand(null!, "", "", 0));
        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void FileOver20MbFailsValidation()
    {
        using var stream = new MemoryStream();
        var result = new UploadDocumentCommandValidator().Validate(
            new UploadDocumentCommand(stream, "guide.pdf", "application/pdf", 20 * 1024 * 1024 + 1));
        Assert.That(result.IsValid, Is.False);
    }
}
