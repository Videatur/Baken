using System.Globalization;
using Azure.Storage.Blobs;

namespace Baken.Infrastructure.Storage;

public sealed record LedgerDigest(DateTimeOffset SavedAt, string Json);

/// <summary>
/// Keeps the ledger digests in a blob container. In Azure the container has an immutability
/// policy, so a digest can't be replaced by whoever tampered with the database.
/// </summary>
public sealed class DigestStore(BlobServiceClient blobs)
{
    public const string ContainerName = "ledger-digests";
    private const string NameFormat = "yyyy/MM/dd/HHmmssfff'.json'";

    private readonly BlobContainerClient _container = blobs.GetBlobContainerClient(ContainerName);

    public Task SaveAsync(string json, DateTimeOffset now, CancellationToken cancellationToken) =>
        _container.UploadBlobAsync(now.UtcDateTime.ToString(NameFormat, CultureInfo.InvariantCulture), BinaryData.FromString(json), cancellationToken);

    /// <summary>Newest first.</summary>
    public async Task<IReadOnlyList<LedgerDigest>> LoadLatestAsync(int count, CancellationToken cancellationToken)
    {
        var names = new List<string>();
        await foreach (var blob in _container.GetBlobsAsync(cancellationToken: cancellationToken))
        {
            names.Add(blob.Name);
        }

        // The names start with the date, so sorting them by name sorts them by age.
        var latest = names.OrderDescending(StringComparer.Ordinal).Take(count);
        var digests = new List<LedgerDigest>();
        foreach (var name in latest)
        {
            digests.Add(await LoadAsync(name, cancellationToken));
        }

        return digests;
    }

    private async Task<LedgerDigest> LoadAsync(string name, CancellationToken cancellationToken)
    {
        var content = await _container.GetBlobClient(name).DownloadContentAsync(cancellationToken);
        var savedAt = DateTime.ParseExact(name, NameFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        return new LedgerDigest(savedAt, content.Value.Content.ToString());
    }
}
