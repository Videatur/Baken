using System.Security.Cryptography;
using Baken.Domain.Common;

namespace Baken.Domain.Evidence;

/// <summary>
/// A document that proves a control is in place. The file itself is in blob storage; this record
/// keeps its fingerprint, so an auditor can check that the file is still the one that was uploaded.
/// </summary>
public sealed class EvidenceFile : AggregateRoot
{
    public const int MaximumSizeInBytes = 10 * 1024 * 1024;
    private const int MaximumNameLength = 200;

    public string ControlCode { get; private init; } = string.Empty;
    public string FileName { get; private init; } = string.Empty;
    public string ContentType { get; private init; } = string.Empty;
    public int SizeInBytes { get; private init; }
    public string Sha256 { get; private init; } = string.Empty;
    public string UploadedBy { get; private init; } = string.Empty;
    public DateTimeOffset UploadedAt { get; private init; }

    /// <summary>Made of ids only: a name chosen by the user never becomes part of a storage path.</summary>
    public string BlobName => $"{TenantId}/{Id}";

    private EvidenceFile()
    {
    }

    public static EvidenceFile Create(
        Guid tenantId, string controlCode, string fileName, ReadOnlySpan<byte> content, string uploadedBy, DateTimeOffset now)
    {
        if (content.Length is 0 or > MaximumSizeInBytes)
        {
            throw new DomainException("A file must be between 1 byte and 10 MB.");
        }

        return new EvidenceFile
        {
            TenantId = tenantId,
            ControlCode = controlCode,
            FileName = CleanName(fileName),
            ContentType = EvidenceFileType.Recognise(fileName, content).ContentType,
            SizeInBytes = content.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(content)),
            UploadedBy = uploadedBy,
            UploadedAt = now,
        };
    }

    /// <summary>Drops any folder the browser sent along. Backslashes are handled too, because the server runs on Linux.</summary>
    private static string CleanName(string fileName)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/')).Trim();
        return name.Length <= MaximumNameLength
            ? name
            : throw new DomainException($"The file name can have at most {MaximumNameLength} characters.");
    }
}
