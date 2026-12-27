using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Baken.Domain.Suppliers;

/// <summary>
/// The secret part of a questionnaire link. The plain value is shown once, to the person who creates the link;
/// the database only gets its hash, so a leaked backup doesn't contain working links.
/// </summary>
public sealed record InvitationToken(string Value)
{
    private const int SizeInBytes = 32;

    /// <summary>
    /// A plain SHA-256 is enough here: unlike a password, 256 random bits can't be guessed,
    /// so there is nothing for a slow, salted hash to protect.
    /// </summary>
    public string Hash => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Value)));

    public static InvitationToken Generate() =>
        new(Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SizeInBytes)));
}
