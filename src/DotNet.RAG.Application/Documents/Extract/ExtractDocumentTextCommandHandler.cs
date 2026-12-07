using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Application.TextExtraction;

namespace DotNet.RAG.Application.Documents.Extract;

public sealed class DocumentNotFoundException(Guid documentId)
    : InvalidOperationException($"Document '{documentId}' was not found.");

public sealed class UnsupportedDocumentFormatException(string contentType)
    : InvalidOperationException($"Document format '{contentType}' is not supported.");

public sealed class ExtractDocumentTextCommandHandler(
    IDocumentRepository repository,
    IDocumentStorageService storage,
    IDocumentTextExtractorSelector extractorSelector) : MediatR.IRequestHandler<ExtractDocumentTextCommand, ExtractDocumentTextResponse>
{
    public async Task<ExtractDocumentTextResponse> Handle(ExtractDocumentTextCommand request, CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(request.DocumentId, cancellationToken)
            ?? throw new DocumentNotFoundException(request.DocumentId);

        if (document.Status is not (DotNet.RAG.Domain.Enums.DocumentStatus.Uploaded or DotNet.RAG.Domain.Enums.DocumentStatus.Failed))
            throw new InvalidOperationException($"Document status '{document.Status}' does not allow extraction.");

        var extractor = extractorSelector.Select(document.ContentType, document.FileName)
            ?? throw new UnsupportedDocumentFormatException(document.ContentType);

        document.MarkProcessing();
        await repository.UpdateAsync(document, cancellationToken);

        try
        {
            await using var stream = await storage.DownloadAsync(document.StoragePath, cancellationToken);
            var text = await extractor.ExtractAsync(stream, cancellationToken);

            document.MarkProcessed();
            await repository.UpdateAsync(document, cancellationToken);

            return new ExtractDocumentTextResponse(
                document.Id,
                document.FileName,
                document.ContentType,
                document.Status.ToString(),
                text);
        }
        catch (OperationCanceledException)
        {
            document.MarkFailed();
            await repository.UpdateAsync(document, CancellationToken.None);
            throw;
        }
        catch
        {
            document.MarkFailed();
            await repository.UpdateAsync(document, CancellationToken.None);
            throw;
        }
    }
}
