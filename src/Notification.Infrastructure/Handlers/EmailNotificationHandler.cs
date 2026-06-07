using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Notification.Application.Abstractions;
using Notification.Domain.Entities;
using Notification.Infrastructure.Options;

namespace Notification.Infrastructure.Handlers;

public sealed class EmailNotificationHandler : INotificationHandler
{
    private readonly EmailOptions _options;
    private readonly ILogger<EmailNotificationHandler> _logger;

    public EmailNotificationHandler(
        IOptions<EmailOptions> options,
        ILogger<EmailNotificationHandler> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task HandleAsync(NotificationRequest notification, CancellationToken cancellationToken = default)
    {
        var message = BuildMessage(notification);

        using var client = new SmtpClient();

        await client.ConnectAsync(
            _options.Host,
            _options.Port,
            _options.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable,
            cancellationToken);

        if (!string.IsNullOrEmpty(_options.Username))
            await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Email sent to {Recipient} with subject '{Subject}'",
            notification.Recipient, notification.Subject);
    }

    private MimeMessage BuildMessage(NotificationRequest notification)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        message.To.Add(MailboxAddress.Parse(notification.Recipient));
        message.Subject = notification.Subject;
        message.Body = new TextPart("plain") { Text = notification.Body };
        return message;
    }
}
