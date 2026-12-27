using Baken.Domain.Common;

namespace Baken.Domain.Evidence;

/// <summary>
/// The kinds of files accepted as evidence. The type is recognised by the first bytes of the file and has to
/// match the extension, so a renamed executable or HTML page is refused.
/// </summary>
public sealed record EvidenceFileType(string Extension, string ContentType, byte[] Signature)
{
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

    private static readonly EvidenceFileType[] Allowed =
    [
        new(".pdf", "application/pdf", "%PDF-"u8.ToArray()),
        new(".png", "image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        new(".jpg", "image/jpeg", [0xFF, 0xD8, 0xFF]),
        new(".jpeg", "image/jpeg", [0xFF, 0xD8, 0xFF]),

        // Office files are zip archives, so only the extension tells them apart.
        new(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ZipSignature),
        new(".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ZipSignature),
    ];

    public static EvidenceFileType Recognise(string fileName, ReadOnlySpan<byte> content)
    {
        var extension = Path.GetExtension(fileName);
        var type = Allowed.FirstOrDefault(type => type.Extension.Equals(extension, StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException("Upload a PDF, PNG, JPEG, Word or Excel file.");

        return content.StartsWith(type.Signature)
            ? type
            : throw new DomainException($"The content of this file doesn't look like a {type.Extension} file.");
    }
}
