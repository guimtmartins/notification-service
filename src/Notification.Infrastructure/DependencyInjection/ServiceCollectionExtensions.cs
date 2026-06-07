using Amazon.Runtime;
using Amazon.SQS;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notification.Application.Abstractions;
using Notification.Application.Services;
using Notification.Infrastructure.Handlers;
using Notification.Infrastructure.Messaging;
using Notification.Infrastructure.Options;
using Polly;
using Polly.Extensions.Http;

namespace Notification.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SqsOptions>(configuration.GetSection(SqsOptions.Section));
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.Section));
        services.Configure<WebhookOptions>(configuration.GetSection(WebhookOptions.Section));

        services.AddSqsConsumer(configuration);
        services.AddNotificationHandlers(configuration);
        services.AddApplicationServices();

        return services;
    }

    private static void AddSqsConsumer(this IServiceCollection services, IConfiguration configuration)
    {
        var serviceUrl = configuration[$"{SqsOptions.Section}:ServiceUrl"];

        services.AddSingleton<IAmazonSQS>(_ =>
        {
            var config = new AmazonSQSConfig();

            if (!string.IsNullOrEmpty(serviceUrl))
            {
                // LocalStack: override endpoint and use dummy credentials
                config.ServiceURL = serviceUrl;
                return new AmazonSQSClient(
                    new BasicAWSCredentials("test", "test"),
                    config);
            }

            // Real AWS: credentials resolved from environment/IAM role as normal
            return new AmazonSQSClient(config);
        });

        services.AddSingleton<IMessageConsumer, SqsMessageConsumer>();
    }

    private static void AddNotificationHandlers(this IServiceCollection services, IConfiguration configuration)
    {
        var webhookOptions = configuration.GetSection(WebhookOptions.Section).Get<WebhookOptions>()
            ?? new WebhookOptions();

        services.AddTransient<INotificationHandler, EmailNotificationHandler>();

        services.AddHttpClient<WebhookNotificationHandler>()
            .AddPolicyHandler(HttpPolicyExtensions
                .HandleTransientHttpError()
                .WaitAndRetryAsync(
                    webhookOptions.RetryCount,
                    attempt => TimeSpan.FromSeconds(Math.Pow(webhookOptions.RetryDelaySeconds, attempt))))
            .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(webhookOptions.TimeoutSeconds));

        services.AddTransient<INotificationHandler, WebhookNotificationHandler>();
    }

    private static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<INotificationDispatcher, NotificationDispatcher>();
        services.AddSingleton<NotificationProcessor>();
    }
}
