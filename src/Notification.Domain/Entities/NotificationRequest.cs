using Notification.Domain.Enums;

namespace Notification.Domain.Entities;

public class NotificationRequest
{
    public Guid Id { get; private set; }
    public string Recipient { get; private set; }
    public string Subject { get; private set; }
    public string Body { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }

    private NotificationRequest()
    {
        Recipient = string.Empty;
        Subject = string.Empty;
        Body = string.Empty;
    }

    public static NotificationRequest Create(
        string recipient,
        string subject,
        string body,
        NotificationChannel channel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(body);

        return new NotificationRequest
        {
            Id = Guid.NewGuid(),
            Recipient = recipient,
            Subject = subject,
            Body = body,
            Channel = channel,
            Status = DeliveryStatus.Pending,
            AttemptCount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkDispatched()
    {
        Status = DeliveryStatus.Dispatched;
        DeliveredAt = DateTime.UtcNow;
    }

    public void MarkFailed()
    {
        AttemptCount++;
        Status = DeliveryStatus.Failed;
    }

    public void MarkDeadLettered()
    {
        Status = DeliveryStatus.DeadLettered;
    }
}
