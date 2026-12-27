using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Configuration;

namespace Baken.Functions.Email;

/// <summary>Sends through Azure Communication Services.</summary>
public sealed class AzureEmailSender(EmailClient client, IConfiguration configuration) : IEmailSender
{
    /// <summary>Waits until the service accepted the message. Delivery itself, or a bounce, comes later.</summary>
    public Task SendAsync(string to, EmailMessage message, CancellationToken cancellationToken) =>
        client.SendAsync(
            WaitUntil.Started,
            configuration["Email:Sender"],
            to,
            message.Subject,
            htmlContent: null,
            plainTextContent: message.Body,
            cancellationToken: cancellationToken);
}
