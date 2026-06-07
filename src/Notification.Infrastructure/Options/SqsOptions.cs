namespace Notification.Infrastructure.Options;

public sealed class SqsOptions
{
    public const string Section = "Aws:Sqs";

    public string QueueUrl { get; init; } = string.Empty;
    public string DeadLetterQueueUrl { get; init; } = string.Empty;
    public string ServiceUrl { get; init; } = string.Empty;
    public int MaxNumberOfMessages { get; init; } = 10;
    public int WaitTimeSeconds { get; init; } = 20;
    public int MaxRetryAttempts { get; init; } = 3;
}
