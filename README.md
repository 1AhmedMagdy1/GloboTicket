# GloboTicket

GloboTicket is a multi-tenant event management platform designed to help organizations manage events and ticketing from one shared system. Each organization (tenant) gets its own workspace for organizing its events, while platform administrators can oversee the service across tenants.

The goal is to give event teams a clear place to manage the event lifecycle and give the platform a foundation that can serve multiple organizations without treating their data as one shared workspace.

## Product direction

GloboTicket is being shaped around two levels of management:

- **Platform administration:** manage and oversee tenants and the overall service.
- **Tenant administration:** manage an organization’s users and its event operations within that tenant’s workspace.

The event management domain is intended to cover events, event categories, and tickets. Tenant-aware access and data isolation are central requirements: users should work within the appropriate organization, and tenant data should be kept separate from other tenants’ data.

## Project structure

The solution is split into these .NET projects:

- **`GloboTicket.API`** — ASP.NET Core Web API and HTTP controllers.
- **`GloboTicket.Application`** — application features, request handling, validation, DTOs, and persistence contracts.
- **`GloboTicket.Domain`** — the domain layer, intended for core business concepts and rules.
- **`GloboTicket.Infrastructure`** — PostgreSQL persistence, identity, Hangfire, and SMTP infrastructure.
- **`GloboTicket.EmailTemplates`** — build-time compiled Razor email templates.
- **`GloboTicket.Infrastructure.Tests`** — tests for authentication email flows, outbox reliability, links, and templates.

The API and Application projects use MediatR for request handling. The Application project also includes FluentValidation. The infrastructure layer contains ASP.NET Core Identity setup and JWT bearer token validation configuration.

## Current development status

This repository is an early-stage foundation for the platform. The solution structure, an initial login request and validator, shared result types, and identity/database configuration are present. Event, event-category, ticket, and user controllers are currently placeholders, and the domain entities and tenant-specific data model have not yet been implemented.

As a result, tenant management, tenant isolation, event and ticket workflows, and the planned platform and tenant dashboards are product goals rather than completed features in the current codebase.

## Technology

- .NET 10 and ASP.NET Core Web API
- Entity Framework Core with PostgreSQL
- ASP.NET Core Identity
- JWT bearer authentication configuration
- MediatR
- FluentValidation

## Transactional email setup

Account confirmation and password recovery emails are written to the PostgreSQL outbox in the same transaction as the related Identity operation. A recurring Hangfire dispatcher enqueues delivery jobs; email is sent outside the HTTP request.

Configure these values through user secrets, environment variables, or the hosting platform's secret store. SMTP credentials are optional as a pair for relays that do not require authentication.

| Configuration key | Environment variable | Requirement |
| --- | --- | --- |
| `Email:Client:BaseUrl` | `Email__Client__BaseUrl` | Client origin only, such as `https://app.example.com`; links use fixed `/confirm-email` and `/reset-password` paths. HTTP is allowed only for loopback development URLs. |
| `Email:Smtp:Host` | `Email__Smtp__Host` | Required SMTP host. |
| `Email:Smtp:Port` | `Email__Smtp__Port` | Required port from 1 to 65535. |
| `Email:Smtp:SenderAddress` | `Email__Smtp__SenderAddress` | Required sender email address. |
| `Email:Smtp:SenderName` | `Email__Smtp__SenderName` | Optional display name. |
| `Email:Smtp:TlsMode` | `Email__Smtp__TlsMode` | Required `StartTls` or `SslOnConnect`; opportunistic or plaintext modes are rejected. |
| `Email:Smtp:Username` | `Email__Smtp__Username` | Optional; set with the password. |
| `Email:Smtp:Password` | `Email__Smtp__Password` | Optional secret; set with the username. |
| `Email:Smtp:TimeoutSeconds` | `Email__Smtp__TimeoutSeconds` | Optional, from 5 to 120; defaults to 20. |

For local setup, use the API project's user-secrets store rather than committing SMTP credentials. Configuration is validated at startup; the API does not connect to SMTP during startup. Apply the database migration with `dotnet ef database update --project GloboTicket.Infrastructure --startup-project GloboTicket.API`.

Registration and all four email-flow endpoints share a five-request-per-minute limit per client IP. Deployments behind a reverse proxy should configure ASP.NET Core forwarded headers for explicitly trusted proxies before the rate limiter runs.

Outbox payloads containing recipient and action-link data are protected with ASP.NET Core Data Protection. Production hosts must provide a persistent key ring, shared by replicas that may process each other's jobs. SMTP delivery is at least once: if SMTP accepts a message and the worker crashes before recording `Sent`, a retry can send a duplicate. Monitor the dispatcher's active backlog age and dead-letter count; investigate dead-lettered rows before removing them.
