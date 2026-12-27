namespace Baken.Functions.Email;

public interface IEmailSender
{
    Task SendAsync(string to, EmailMessage message, CancellationToken cancellationToken);
}
