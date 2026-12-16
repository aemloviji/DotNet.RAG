using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Infrastructure.Storage;

public sealed partial class AzureBlobDocumentStorageService : IDocumentStorageService
{
    private readonly BlobContainerClient _container;

    public AzureBlobDocumentStorageService(IOptions<DocumentStorageOptions> options)
    {
        var value = options.Value;
        _container = new BlobContainerClient(value.ConnectionString, value.ContainerName);
    }

    public async Task<string> UploadAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        await _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);

        var extension = Path.GetExtension(originalFileName);
        var blobName = $"{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var blob = _container.GetBlobClient(blobName);

        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, cancellationToken);

        return blobName;
    }

    public async Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(storagePath);
        await blob.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);
    }
}
