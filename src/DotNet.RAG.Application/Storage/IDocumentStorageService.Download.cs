using DotNet.RAG.Application.Repositories;

namespace DotNet.RAG.Application.Storage;

public partial interface IDocumentStorageService
{
    Task<Stream> DownloadAsync(string storagePath, CancellationToken cancellationToken = default);
}
