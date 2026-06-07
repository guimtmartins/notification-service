using Notification.Domain.Events;

namespace Notification.Application.Abstractions;

public interface IMessageConsumer
{
    Task StartAsync(Func<NotificationRequestedEvent, CancellationToken, Task> handler, CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
