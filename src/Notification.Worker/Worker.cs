using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Notification.Application.Abstractions;
using Notification.Application.Services;

namespace Notification.Worker;

public sealed class Worker : BackgroundService
{
    private readonly IMessageConsumer _consumer;
    private readonly NotificationProcessor _processor;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IMessageConsumer consumer,
        NotificationProcessor processor,
        ILogger<Worker> logger)
    {
        _consumer = consumer;
        _processor = processor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification Worker starting");

        await _consumer.StartAsync(
            (evt, ct) => _processor.ProcessAsync(evt, ct),
            stoppingToken);

        _logger.LogInformation("Notification Worker stopped");
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Notification Worker shutting down");
        await _consumer.StopAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
