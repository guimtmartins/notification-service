# Notification Service

An event-driven notification microservice built with **.NET 10**, **AWS SQS** and **Clean Architecture** — designed to consume events from a message queue and dispatch notifications through multiple channels (Email and Webhook).

This project demonstrates real-world distributed systems patterns: publisher/subscriber, retry policies, dead-letter queues, idempotent consumers, and infrastructure portability via LocalStack.

---

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        AWS SQS / LocalStack                 │
│              notifications queue  |  notifications-dlq      │
└──────────────────────┬──────────────────────────────────────┘
                       │ poll (long-polling, 20s)
                       ▼
┌──────────────────────────────────────────────────────────────┐
│                     Notification.Worker                      │
│               BackgroundService (IHostedService)             │
└──────────────────────┬───────────────────────────────────────┘
                       │
                       ▼
┌──────────────────────────────────────────────────────────────┐
│                   Notification.Application                   │
│                                                              │
│   NotificationProcessor  ──►  NotificationDispatcher        │
│                                    │           │             │
│                              EmailHandler  WebhookHandler    │
└──────────────────────────────────────────────────────────────┘
```

### Layer responsibilities

| Layer | Responsibility |
|---|---|
| **Domain** | Entities, enums, domain events — zero external dependencies |
| **Application** | Use cases, interfaces, dispatcher logic |
| **Infrastructure** | SQS consumer, email (MailKit), webhook (HttpClient + Polly) |
| **Worker** | .NET hosted service — entry point and DI composition root |

Dependencies always point inward. Infrastructure implements Application interfaces; Application has no knowledge of Infrastructure.

---

## Tech Stack

| Concern | Technology |
|---|---|
| Runtime | .NET 10 Worker Service |
| Message Broker | AWS SQS (LocalStack for local dev) |
| Email | MailKit + MailHog (local SMTP) |
| Webhook | HttpClient + Polly (exponential retry) |
| Logging | Serilog (structured, console sink) |
| Tests | xUnit + NSubstitute |
| Containerisation | Docker Compose |

---

## Key Patterns

- **Event-driven consumer** — long-polling SQS with configurable batch size and wait time
- **Retry with dead-letter queue** — failed messages are retried up to `MaxRetryAttempts` times; on exhaustion they are forwarded to the DLQ with metadata (`OriginalMessageId`, `FailedAt`)
- **Channel dispatcher** — routes each `NotificationRequest` to the correct handler based on `NotificationChannel` enum; new channels require only a new `INotificationHandler` implementation
- **Polly resilience** — webhook handler uses exponential back-off retry policy (`2^attempt` seconds) for transient HTTP failures
- **LocalStack portability** — when `ServiceUrl` is set, dummy credentials are injected; otherwise the default AWS credential chain is used — same binary, different config

---

## Project Structure

```
src/
├── Notification.Domain/
│   ├── Entities/           NotificationRequest.cs
│   ├── Enums/              NotificationChannel.cs, DeliveryStatus.cs
│   ├── Events/             NotificationRequestedEvent.cs
│   └── Exceptions/         NotificationDomainException.cs
│
├── Notification.Application/
│   ├── Abstractions/       INotificationHandler, INotificationDispatcher, IMessageConsumer
│   └── Services/           NotificationDispatcher.cs, NotificationProcessor.cs
│
├── Notification.Infrastructure/
│   ├── Messaging/          SqsMessageConsumer.cs
│   ├── Handlers/           EmailNotificationHandler.cs, WebhookNotificationHandler.cs
│   ├── Options/            SqsOptions.cs, EmailOptions.cs, WebhookOptions.cs
│   └── DependencyInjection/ ServiceCollectionExtensions.cs
│
└── Notification.Worker/
    ├── Worker.cs            BackgroundService
    ├── Program.cs           Host bootstrap + Serilog
    ├── appsettings.json     Pre-configured for LocalStack + MailHog
    └── Dockerfile           Multi-stage build

tests/
├── Notification.Tests.Unit/
│   ├── Domain/             NotificationRequestTests.cs
│   └── Application/        NotificationDispatcherTests.cs
└── Notification.Tests.Integration/

scripts/
├── localstack-init.sh      Creates SQS queues on LocalStack startup
└── publish-message.ps1     Helper script to publish test messages
```

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- AWS CLI (for publishing test messages)

### 1. Start infrastructure

```bash
docker compose up localstack mailhog -d
```

This will start:
- **LocalStack** on `http://localhost:4566` — SQS emulation
- **MailHog** on `http://localhost:1025` (SMTP) and `http://localhost:8025` (inbox UI)

The `localstack-init.sh` script runs automatically and creates:
- `notifications` — main queue (VisibilityTimeout: 60s, RedrivePolicy: 3 attempts)
- `notifications-dlq` — dead-letter queue

### 2. Run the Worker

```bash
dotnet run --project src/Notification.Worker
```

Expected output:
```
[HH:mm:ss INF] Notification Worker starting
[HH:mm:ss INF] SQS consumer started on queue http://localhost:4566/000000000000/notifications
```

### 3. Publish a test message

```powershell
.\scripts\publish-message.ps1
```

Options:
```powershell
# Email (default)
.\scripts\publish-message.ps1

# Custom recipient and subject
.\scripts\publish-message.ps1 -Recipient "you@example.com" -Subject "Welcome"

# Webhook (use https://webhook.site to get a test URL)
.\scripts\publish-message.ps1 -Channel Webhook -Recipient "https://webhook.site/your-id"
```

### 4. View the email

Open **http://localhost:8025** in your browser to see the received email in MailHog.

### 5. Run tests

```bash
dotnet test
```

---

## Configuration

All settings are in `src/Notification.Worker/appsettings.json` and can be overridden via environment variables (Docker Compose does this automatically).

| Key | Default | Description |
|---|---|---|
| `Aws:Sqs:QueueUrl` | `http://localhost:4566/000000000000/notifications` | Main queue URL |
| `Aws:Sqs:DeadLetterQueueUrl` | `http://localhost:4566/000000000000/notifications-dlq` | DLQ URL |
| `Aws:Sqs:ServiceUrl` | `http://localhost:4566` | LocalStack endpoint (leave empty for real AWS) |
| `Aws:Sqs:MaxRetryAttempts` | `3` | Attempts before sending to DLQ |
| `Aws:Sqs:WaitTimeSeconds` | `20` | SQS long-polling wait time |
| `Email:Host` | `localhost` | SMTP host |
| `Email:Port` | `1025` | SMTP port |
| `Webhook:RetryCount` | `3` | HTTP retry attempts |
| `Webhook:RetryDelaySeconds` | `2` | Base delay (exponential: `2^attempt` seconds) |

### Deploying to real AWS

Set the following and remove `ServiceUrl`:

```json
{
  "Aws": {
    "Sqs": {
      "QueueUrl": "https://sqs.ap-southeast-2.amazonaws.com/123456789/notifications",
      "DeadLetterQueueUrl": "https://sqs.ap-southeast-2.amazonaws.com/123456789/notifications-dlq",
      "ServiceUrl": ""
    }
  }
}
```

Credentials are resolved automatically from the environment (IAM role, `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY`, or `~/.aws/credentials`).

---

## Message Contract

The service expects messages in the following JSON format:

```json
{
  "NotificationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "Recipient": "user@example.com",
  "Subject": "Your subject here",
  "Body": "Notification body content",
  "Channel": 0,
  "OccurredAt": "2026-06-07T00:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `NotificationId` | `guid` | Idempotency key |
| `Recipient` | `string` | Email address (Email channel) or URL (Webhook channel) |
| `Channel` | `int` | `0` = Email, `1` = Webhook |

---

## Running with Docker Compose (full stack)

```bash
docker compose up --build
```

This builds the Worker image and starts all services together. The Worker waits for LocalStack and MailHog to be healthy before starting (via `depends_on` conditions).

---

## Roadmap

- [x] Clean Architecture solution structure
- [x] Domain model with encapsulated state transitions
- [x] SQS consumer with long-polling, retry and dead-letter routing
- [x] Email channel via MailKit
- [x] Webhook channel via Polly exponential retry
- [x] Docker Compose with LocalStack and MailHog
- [x] Unit tests (Domain + Application layers)
- [ ] Integration tests with Testcontainers
- [ ] GitHub Actions CI pipeline
- [ ] OpenTelemetry tracing
