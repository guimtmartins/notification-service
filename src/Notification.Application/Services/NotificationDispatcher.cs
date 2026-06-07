using Microsoft.Extensions.Logging;
using Notification.Application.Abstractions;
using Notification.Domain.Entities;
using Notification.Domain.Enums;

namespace Notification.Application.Services;

public sealed class NotificationDispatcher : INotificationDispatcher
{
    private readonly IReadOnlyDictionary<NotificationChannel, INotificationHandler> _handlers;
    private readonly ILogger<NotificationDispatcher> _logger;

    public NotificationDispatcher(
        IEnumerable<INotificationHandler> handlers,
        ILogger<NotificationDispatcher> logger)
    {
        _handlers = handlers.ToDictionary(h => ResolveChannel(h));
        _logger = logger;
    }

    public async Task DispatchAsync(NotificationRequest notification, CancellationToken cancellationToken = default)
    {
        if (!_handlers.TryGetValue(notification.Channel, out var handler))
        {
            _logger.LogWarning("No handler registered for channel {Channel}", notification.Channel);
            notification.MarkFailed();
            return;
        }

        try
        {
            _logger.LogInformation(
                "Dispatching notification {Id} via {Channel}",
                notification.Id, notification.Channel);

            await handler.HandleAsync(notification, cancellationToken);
            notification.MarkDispatched();

            _logger.LogInformation("Notification {Id} dispatched successfully", notification.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to dispatch notification {Id}", notification.Id);
            notification.MarkFailed();
            throw;
        }
    }

    private static NotificationChannel ResolveChannel(INotificationHandler handler)
    {
        var typeName = handler.GetType().Name;

        return typeName switch
        {
            var n when n.Contains("Email") => NotificationChannel.Email,
            var n when n.Contains("Webhook") => NotificationChannel.Webhook,
            _ => throw new InvalidOperationException($"Cannot resolve channel for handler '{typeName}'")
        };
    }
}
