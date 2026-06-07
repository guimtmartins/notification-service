namespace Notification.Infrastructure.Options;

public sealed class WebhookOptions
{
    public const string Section = "Webhook";

    public int RetryCount { get; init; } = 3;
    public int RetryDelaySeconds { get; init; } = 2;
    public int TimeoutSeconds { get; init; } = 30;
}
