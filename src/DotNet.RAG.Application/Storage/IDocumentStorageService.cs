using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Application.Storage;

public partial interface IDocumentStorageService
{
    Task<string> UploadAsync(Stream content, string originalFileName, string contentType, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default);
}
