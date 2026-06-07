# Notification Service

An event-driven notification microservice built with .NET 10, RabbitMQ, and Clean Architecture.

## Overview

This service consumes events from a message broker (RabbitMQ) and dispatches notifications through multiple channels — email and webhooks. It demonstrates real-world patterns used in distributed systems: publisher/subscriber, retry policies, dead-letter queues, and idempotent consumers.

## Architecture

```
src/
├── Notification.Domain/         # Entities, enums, domain events
├── Notification.Application/    # Use cases, interfaces, handlers
├── Notification.Infrastructure/ # RabbitMQ, SMTP, Webhook implementations
└── Notification.Worker/         # .NET Worker Service (entry point)

tests/
├── Notification.Tests.Unit/        # Domain and application layer tests
└── Notification.Tests.Integration/ # Infrastructure tests with real dependencies
```

Clean Architecture layers — dependencies point inward. Domain has zero external references.

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 Worker Service |
| Message Broker | RabbitMQ (Docker) |
| Email | MailKit (SMTP) |
| Webhook | HttpClient + Polly retry |
| Tests | xUnit + NSubstitute + Testcontainers |
| Containerisation | Docker Compose |

## Getting Started

### Prerequisites

- .NET 10 SDK
- Docker Desktop

### Run locally

```bash
docker compose up -d        # starts RabbitMQ
dotnet run --project src/Notification.Worker
```

### Run tests

```bash
dotnet test
```

## Roadmap

- [x] Solution scaffold with Clean Architecture
- [ ] Domain model (NotificationRequest, Channel, DeliveryStatus)
- [ ] Application layer (INotificationHandler, dispatcher)
- [ ] RabbitMQ consumer with retry and dead-letter queue
- [ ] Email channel (MailKit)
- [ ] Webhook channel (Polly)
- [ ] Docker Compose setup
- [ ] Integration tests with Testcontainers
