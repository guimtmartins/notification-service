using Notification.Domain.Entities;
using Notification.Domain.Enums;

namespace Notification.Tests.Unit.Domain;

public class NotificationRequestTests
{
    [Fact]
    public void Create_ShouldReturnPendingNotification()
    {
        var notification = NotificationRequest.Create(
            "user@example.com", "Welcome", "Hello!", NotificationChannel.Email);

        Assert.Equal(DeliveryStatus.Pending, notification.Status);
        Assert.Equal(0, notification.AttemptCount);
        Assert.NotEqual(Guid.Empty, notification.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenRecipientIsEmpty(string recipient)
    {
        Assert.Throws<ArgumentException>(() =>
            NotificationRequest.Create(recipient, "Subject", "Body", NotificationChannel.Email));
    }

    [Fact]
    public void MarkDispatched_ShouldSetStatusAndDeliveredAt()
    {
        var notification = NotificationRequest.Create(
            "user@example.com", "Subject", "Body", NotificationChannel.Email);

        notification.MarkDispatched();

        Assert.Equal(DeliveryStatus.Dispatched, notification.Status);
        Assert.NotNull(notification.DeliveredAt);
    }

    [Fact]
    public void MarkFailed_ShouldIncrementAttemptCount()
    {
        var notification = NotificationRequest.Create(
            "user@example.com", "Subject", "Body", NotificationChannel.Webhook);

        notification.MarkFailed();
        notification.MarkFailed();

        Assert.Equal(DeliveryStatus.Failed, notification.Status);
        Assert.Equal(2, notification.AttemptCount);
    }

    [Fact]
    public void MarkDeadLettered_ShouldSetCorrectStatus()
    {
        var notification = NotificationRequest.Create(
            "user@example.com", "Subject", "Body", NotificationChannel.Email);

        notification.MarkDeadLettered();

        Assert.Equal(DeliveryStatus.DeadLettered, notification.Status);
    }
}
