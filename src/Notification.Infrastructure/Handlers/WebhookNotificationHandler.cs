using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Notification.Application.Abstractions;
using Notification.Domain.Entities;

namespace Notification.Infrastructure.Handlers;

public sealed class WebhookNotificationHandler : INotificationHandler
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WebhookNotificationHandler> _logger;

    public WebhookNotificationHandler(HttpClient httpClient, ILogger<WebhookNotificationHandler> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task HandleAsync(NotificationRequest notification, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            notificationId = notification.Id,
            subject = notification.Subject,
            body = notification.Body,
            sentAt = DateTime.UtcNow
        };

        var response = await _httpClient.PostAsJsonAsync(notification.Recipient, payload, cancellationToken);

        response.EnsureSuccessStatusCode();

        _logger.LogInformation("Webhook delivered to {Url}, status {StatusCode}",
            notification.Recipient, (int)response.StatusCode);
    }
}
