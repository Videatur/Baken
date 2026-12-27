using System.Net.Mail;

namespace Baken.Domain.Common;

/// <summary>Checks and normalises the e-mail addresses typed by users.</summary>
internal static class EmailAddress
{
    public static string Parse(string? value)
    {
        var trimmed = value?.Trim();

        // MailAddress also accepts "Name <address>"; only a bare address is wanted here.
        if (!MailAddress.TryCreate(trimmed, out var address) || address.Address != trimmed)
        {
            throw new DomainException("Enter a valid e-mail address.");
        }

        return address.Address.ToLowerInvariant();
    }
}
