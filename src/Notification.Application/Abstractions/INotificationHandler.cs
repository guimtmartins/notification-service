using Notification.Domain.Entities;

namespace Notification.Application.Abstractions;

public interface INotificationHandler
{
    Task HandleAsync(NotificationRequest notification, CancellationToken cancellationToken = default);
}
