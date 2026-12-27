using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Baken.Domain.Evidence;

namespace Baken.Infrastructure.Storage;

/// <summary>Stores the evidence files themselves. The container is private: files are only served through the API.</summary>
public sealed class EvidenceStore(BlobServiceClient blobs)
{
    public const string ContainerName = "evidence";

    private readonly BlobContainerClient _container = blobs.GetBlobContainerClient(ContainerName);

    public Task SaveAsync(EvidenceFile file, byte[] content, CancellationToken cancellationToken) =>
        _container.GetBlobClient(file.BlobName).UploadAsync(
            BinaryData.FromBytes(content),
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = file.ContentType } },
            cancellationToken);

    public Task<Stream> OpenAsync(EvidenceFile file, CancellationToken cancellationToken) =>
        _container.GetBlobClient(file.BlobName).OpenReadAsync(cancellationToken: cancellationToken);
}
