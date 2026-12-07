using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Application.Documents.Upload;

public sealed class UploadDocumentCommandHandler(
    IDocumentStorageService storage,
    IDocumentRepository repository) : MediatR.IRequestHandler<UploadDocumentCommand, UploadDocumentResponse>
{
    public async Task<UploadDocumentResponse> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        string? storagePath = null;
        try
        {
            storagePath = await storage.UploadAsync(request.Content, request.FileName, request.ContentType, cancellationToken);
            var document = new Document(request.FileName, request.ContentType, request.Length, storagePath);
            await repository.AddAsync(document, cancellationToken);

            return new UploadDocumentResponse(
                document.Id, document.FileName, document.ContentType, document.FileSize,
                document.StoragePath, document.Status.ToString(), document.CreatedAt);
        }
        catch (OperationCanceledException)
        {
            if (storagePath is not null)
            {
                try { await storage.DeleteAsync(storagePath, CancellationToken.None); } catch { }
            }
            throw;
        }
        catch
        {
            if (storagePath is not null)
            {
                try { await storage.DeleteAsync(storagePath, CancellationToken.None); } catch { }
            }
            throw;
        }
    }
}
