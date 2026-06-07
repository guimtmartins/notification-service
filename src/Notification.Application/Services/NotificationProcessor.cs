using Microsoft.Extensions.Logging;
using Notification.Application.Abstractions;
using Notification.Domain.Entities;
using Notification.Domain.Events;

namespace Notification.Application.Services;

public sealed class NotificationProcessor
{
    private readonly INotificationDispatcher _dispatcher;
    private readonly ILogger<NotificationProcessor> _logger;

    public NotificationProcessor(
        INotificationDispatcher dispatcher,
        ILogger<NotificationProcessor> logger)
    {
        _dispatcher = dispatcher;
        _logger = logger;
    }

    public async Task ProcessAsync(NotificationRequestedEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing notification event {NotificationId} for {Recipient}",
            @event.NotificationId, @event.Recipient);

        var notification = NotificationRequest.Create(
            @event.Recipient,
            @event.Subject,
            @event.Body,
            @event.Channel);

        await _dispatcher.DispatchAsync(notification, cancellationToken);
    }
}
