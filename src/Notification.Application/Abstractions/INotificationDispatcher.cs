using Notification.Domain.Entities;

namespace Notification.Application.Abstractions;

public interface INotificationDispatcher
{
    Task DispatchAsync(NotificationRequest notification, CancellationToken cancellationToken = default);
}
