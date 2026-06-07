using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Notification.Application.Abstractions;
using Notification.Domain.Events;
using Notification.Infrastructure.Options;

namespace Notification.Infrastructure.Messaging;

public sealed class SqsMessageConsumer : IMessageConsumer
{
    private readonly IAmazonSQS _sqs;
    private readonly SqsOptions _options;
    private readonly ILogger<SqsMessageConsumer> _logger;

    public SqsMessageConsumer(
        IAmazonSQS sqs,
        IOptions<SqsOptions> options,
        ILogger<SqsMessageConsumer> logger)
    {
        _sqs = sqs;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(
        Func<NotificationRequestedEvent, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("SQS consumer started on queue {QueueUrl}", _options.QueueUrl);

        while (!cancellationToken.IsCancellationRequested)
        {
            var response = await PollAsync(cancellationToken);

            foreach (var message in response.Messages ?? [])
            {
                await ProcessMessageAsync(message, handler, cancellationToken);
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("SQS consumer stopped");
        return Task.CompletedTask;
    }

    private async Task<ReceiveMessageResponse> PollAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _sqs.ReceiveMessageAsync(new ReceiveMessageRequest
            {
                QueueUrl = _options.QueueUrl,
                MaxNumberOfMessages = _options.MaxNumberOfMessages,
                WaitTimeSeconds = _options.WaitTimeSeconds,
                MessageSystemAttributeNames = [MessageSystemAttributeName.ApproximateReceiveCount]
            }, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Error polling SQS queue");
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new ReceiveMessageResponse();
        }
    }

    private async Task ProcessMessageAsync(
        Message message,
        Func<NotificationRequestedEvent, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        var receiveCount = GetReceiveCount(message);

        try
        {
            var @event = JsonSerializer.Deserialize<NotificationRequestedEvent>(message.Body)
                ?? throw new InvalidOperationException("Failed to deserialize message body");

            await handler(@event, cancellationToken);

            await _sqs.DeleteMessageAsync(_options.QueueUrl, message.ReceiptHandle, cancellationToken);

            _logger.LogInformation("Message {MessageId} processed and deleted", message.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process message {MessageId} (attempt {Attempt}/{Max})",
                message.MessageId, receiveCount, _options.MaxRetryAttempts);

            if (receiveCount >= _options.MaxRetryAttempts)
            {
                await SendToDeadLetterAsync(message, cancellationToken);
                await _sqs.DeleteMessageAsync(_options.QueueUrl, message.ReceiptHandle, cancellationToken);
            }
        }
    }

    private async Task SendToDeadLetterAsync(Message message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_options.DeadLetterQueueUrl))
            return;

        try
        {
            await _sqs.SendMessageAsync(new SendMessageRequest
            {
                QueueUrl = _options.DeadLetterQueueUrl,
                MessageBody = message.Body,
                MessageAttributes = new Dictionary<string, MessageAttributeValue>
                {
                    ["OriginalMessageId"] = new() { StringValue = message.MessageId, DataType = "String" },
                    ["FailedAt"] = new() { StringValue = DateTime.UtcNow.ToString("O"), DataType = "String" }
                }
            }, cancellationToken);

            _logger.LogWarning("Message {MessageId} sent to dead-letter queue", message.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send message {MessageId} to dead-letter queue", message.MessageId);
        }
    }

    private static int GetReceiveCount(Message message)
    {
        if (message.Attributes.TryGetValue("ApproximateReceiveCount", out var value)
            && int.TryParse(value, out var count))
            return count;

        return 1;
    }
}
