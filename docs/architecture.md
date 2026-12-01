# DKH.CustomerService -- Architecture

## Overview

DKH.CustomerService is a .NET 10 microservice following Clean Architecture with CQRS (MediatR). It manages customer profiles, delivery addresses, wishlists, preferences, contact verification, and external identity linking for Telegram Mini App storefronts.

## Architecture Documentation

### Central Architecture Repository

Detailed architecture documentation is maintained in the DKH.Architecture repository:

- **English:** [DKH.Architecture -- CustomerService (EN)](https://github.com/GZDKH/DKH.Architecture/blob/main/en/services/backend/customer-service/README.md)
- **Russian:** [DKH.Architecture -- CustomerService (RU)](https://github.com/GZDKH/DKH.Architecture/blob/main/ru/services/backend/customer-service/README.md)

### Local Documentation

```
docs/
├── README.md              # Documentation index
├── domain-model.md        # Entities, value objects, enums, domain events
├── grpc-api.md            # gRPC service definitions and methods
├── database.md            # Schema, tables, indexes, migrations
├── architecture.md        # This file -- architecture overview
└── ru/                    # Russian translations (pending)
```

## Project Structure

```mermaid
graph TD
    subgraph "DKH.CustomerService"
        API[Api<br/>gRPC Services, Program.cs]
        APP[Application<br/>Commands, Queries, Handlers]
        DOM[Domain<br/>Entities, Value Objects]
        INF[Infrastructure<br/>EF Core, Repositories]
        CON[Contracts<br/>Proto definitions]
    end

    API --> APP
    API --> CON
    APP --> DOM
    INF --> DOM
    INF --> APP
    API --> INF
```

### Layer Responsibilities

| Layer | Project | Responsibility |
|-------|---------|---------------|
| **Api** | `DKH.CustomerService.Api` | gRPC service implementations, DI registration, Program.cs entry point |
| **Application** | `DKH.CustomerService.Application` | MediatR command/query handlers, FluentValidation validators, mappers |
| **Domain** | `DKH.CustomerService.Domain` | Entities, value objects, enums, domain events, aggregate roots |
| **Infrastructure** | `DKH.CustomerService.Infrastructure` | EF Core DbContext, entity configurations, repositories, migrations |
| **Contracts** | `DKH.CustomerService.Contracts` | Protobuf schema definitions (`proto/customer/`) |

## Key Patterns

### Clean Architecture

Dependencies flow inward: Api -> Application -> Domain. Infrastructure implements interfaces defined in Application/Domain.

### CQRS with MediatR

Commands and queries are separated into distinct handler classes under `Application/Features/<Entity>/Commands/` and `Application/Features/<Entity>/Queries/`.

### Contact verification use cases

The verification transport retains self-access authorization, caller matching and storefront resolution, then delegates its four methods to `Application/ContactVerification/IContactVerificationUseCases`. The scoped implementation owns profile lookup, stored-contact comparison, the existing verification-provider call and success-only persistence. Email comparison ignores case, phone comparison is ordinal, and both compare trimmed values while forwarding the stored contact to the provider.

This direct Application port preserves the existing provider/transaction boundary. The Platform MediatR relational outbox pipeline wraps handlers in a transaction; contact verification keeps provider effects at their previous position and uses the existing repository save behavior. Provider failures/unavailability, status/error/expiry mapping and caller cancellation remain unchanged.

### DDD with Aggregate Root

`CustomerProfileEntity` is the single aggregate root. All mutations to child entities (addresses, wishlist items, external identities) go through the aggregate or are scoped to the aggregate boundary.

### Multi-Tenancy

All data is scoped by `StorefrontId` using the `IPlatformStorefrontScoped` interface from DKH.Platform. Query filters enforce tenant isolation automatically.

### GDPR Compliance

The service supports data export (`ExportCustomerData`) and anonymization (`DeleteCustomerData` / `Anonymize`) for GDPR right-to-erasure and right-to-portability.

## Service Communication

```mermaid
graph LR
    subgraph Consumers
        SG[StorefrontGateway :5006]
        AG[AdminGateway :5005]
    end

    subgraph Service
        CS[CustomerService :5010]
    end

    subgraph Dependencies
        PG[(PostgreSQL<br/>dkh_customers)]
    end

    SG -->|gRPC| CS
    AG -->|gRPC| CS
    CS --> PG
```

### Consumers

| Consumer | Protocol | Operations |
|----------|----------|------------|
| StorefrontGateway | gRPC | Profile CRUD, addresses, wishlist, preferences, verification, identity linking |
| AdminGateway | gRPC | Platform-global account administration plus explicitly storefront-scoped customer membership management |
| OrderService | gRPC | Address lookup for delivery |
| CartService | Reference | Links via CustomerId |

## Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Runtime | .NET | 10.0 |
| ORM | Entity Framework Core | 10.0.2 |
| Database Provider | Npgsql | 10.0.0 |
| Database | PostgreSQL | dkh_customers |
| Protocol | gRPC (HTTP/2) | Port 5010 |
| CQRS | MediatR | via DKH.Platform |
| Validation | FluentValidation | via DKH.Platform |
| Platform | DKH.Platform | Shared infrastructure |

## Configuration

| Setting | Location | Description |
|---------|----------|-------------|
| `ConnectionStrings:Default` | `appsettings.json` | PostgreSQL connection string |
| `Platform:*` | `appsettings.json` | DKH.Platform configuration sections |
| Port | `5010` | gRPC service port |

*Last updated: February 2026*


## Application transport boundaries (Customer #57)

Contact verification enters `IContactVerificationUseCases` through four typed methods. The existing verification provider and repository remain inside Application. The transport retains its authentication metadata and storefront selection. Direct calls preserve the original provider/save boundary without placing an external verification send inside a MediatR transaction retry.

`CustomerStorefrontMembership.EnsureAsync` preserves the two existing command executions: complete account ensure, resolve the current storefront, then take the authentication timestamp and ensure membership. A request-local callback keeps scope refusal after account completion. No enclosing transaction or retry is added.

Delivery-contact selectors are constructed and validated by `DeliveryContactInputs` before dispatch. `NotificationRecipientIdentity` retains the configured issuer alias and opaque subject normalization. These moves preserve existing delivery-contact and notification policies; their separately owned acceptance remains separate.

The owner-local compiler manifest declares all 88 registered RPCs individually, covering 74 Application dispatch groups and 14 existing technical adapters. Generic Address helpers bind concrete request and reply symbols at their actual caller. Notification recipient reads retain the caller token linked to the same HTTP request-abort lifetime and the existing five-second window. Compiler controls refuse substituted requests, inputs, tokens and discarded completion. Qualification checks the pinned publisher manifest and each unchanged engine member before recording compiler-bound operations. [Accepted Common 1.2.5 engine](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/2a6b48d52dc278db8f19a6e46cfbdecb30e8f4ca/docs/verification/a71-common125-engine.md)
