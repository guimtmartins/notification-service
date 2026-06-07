using Microsoft.Extensions.Logging.Abstractions;
using Notification.Application.Abstractions;
using Notification.Application.Services;
using Notification.Domain.Entities;
using Notification.Domain.Enums;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Notification.Tests.Unit.Application;

public class NotificationDispatcherTests
{
    private readonly INotificationHandler _emailInner;
    private readonly INotificationHandler _webhookInner;
    private readonly NotificationDispatcher _sut;

    public NotificationDispatcherTests()
    {
        _emailInner = Substitute.For<INotificationHandler>();
        _webhookInner = Substitute.For<INotificationHandler>();

        // Concrete wrappers whose type names contain "Email"/"Webhook" for channel resolution
        _sut = new NotificationDispatcher(
            [new FakeEmailHandler(_emailInner), new FakeWebhookHandler(_webhookInner)],
            NullLogger<NotificationDispatcher>.Instance);
    }

    [Fact]
    public async Task DispatchAsync_ShouldCallEmailHandler_WhenChannelIsEmail()
    {
        var notification = NotificationRequest.Create(
            "user@example.com", "Subject", "Body", NotificationChannel.Email);

        await _sut.DispatchAsync(notification);

        await _emailInner.Received(1).HandleAsync(notification, Arg.Any<CancellationToken>());
        Assert.Equal(DeliveryStatus.Dispatched, notification.Status);
    }

    [Fact]
    public async Task DispatchAsync_ShouldCallWebhookHandler_WhenChannelIsWebhook()
    {
        var notification = NotificationRequest.Create(
            "https://hooks.example.com/notify", "Subject", "Body", NotificationChannel.Webhook);

        await _sut.DispatchAsync(notification);

        await _webhookInner.Received(1).HandleAsync(notification, Arg.Any<CancellationToken>());
        Assert.Equal(DeliveryStatus.Dispatched, notification.Status);
    }

    [Fact]
    public async Task DispatchAsync_ShouldMarkFailed_AndRethrow_WhenHandlerThrows()
    {
        var notification = NotificationRequest.Create(
            "user@example.com", "Subject", "Body", NotificationChannel.Email);

        _emailInner
            .HandleAsync(Arg.Any<NotificationRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new Exception("SMTP unavailable"));

        await Assert.ThrowsAsync<Exception>(() => _sut.DispatchAsync(notification));
        Assert.Equal(DeliveryStatus.Failed, notification.Status);
    }

    private sealed class FakeEmailHandler(INotificationHandler inner) : INotificationHandler
    {
        public Task HandleAsync(NotificationRequest notification, CancellationToken cancellationToken = default)
            => inner.HandleAsync(notification, cancellationToken);
    }

    private sealed class FakeWebhookHandler(INotificationHandler inner) : INotificationHandler
    {
        public Task HandleAsync(NotificationRequest notification, CancellationToken cancellationToken = default)
            => inner.HandleAsync(notification, cancellationToken);
    }
}
