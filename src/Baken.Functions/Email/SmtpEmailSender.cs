using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace Baken.Functions.Email;

/// <summary>Sends to the local mail catcher of docker compose. It has no encryption or sign-in, so it isn't meant for real mail.</summary>
public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    private const int DefaultPort = 1025;

    public async Task SendAsync(string to, EmailMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient();
        await client.ConnectAsync(
            Require("Email:Smtp:Host"),
            configuration.GetValue("Email:Smtp:Port", DefaultPort),
            SecureSocketOptions.None,
            cancellationToken);
        await client.SendAsync(new SendRequest(CreateMimeMessage(to, message)), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }

    private MimeMessage CreateMimeMessage(string to, EmailMessage message)
    {
        var mail = new MimeMessage
        {
            Subject = message.Subject,
            Body = new TextPart("plain") { Text = message.Body },
        };
        mail.From.Add(MailboxAddress.Parse(Require("Email:Sender")));
        mail.To.Add(MailboxAddress.Parse(to));
        return mail;
    }

    private string Require(string key) =>
        configuration[key] ?? throw new InvalidOperationException($"{key} is missing.");
}
