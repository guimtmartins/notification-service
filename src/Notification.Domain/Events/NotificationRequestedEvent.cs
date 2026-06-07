using Notification.Domain.Enums;

namespace Notification.Domain.Events;

public record NotificationRequestedEvent(
    Guid NotificationId,
    string Recipient,
    string Subject,
    string Body,
    NotificationChannel Channel,
    DateTime OccurredAt);
