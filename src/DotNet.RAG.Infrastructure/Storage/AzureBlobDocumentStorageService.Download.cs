using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using DotNet.RAG.Application.Storage;

namespace DotNet.RAG.Infrastructure.Storage;

public sealed partial class AzureBlobDocumentStorageService
{
    public async Task<Stream> DownloadAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(storagePath);
        var response = await blob.DownloadStreamingAsync(cancellationToken: cancellationToken);
        return response.Value.Content;
    }
}
