# Proposal

## Why

[Infrastructure #221](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/issues/221)
retires the temporary client exception in CustomerService #62. The new SDK
must use the service toolchain without altering the transport or the input
identities recorded by the native compiler checks.

## What Changes

**Breaking package change.** Publish Contracts 2.0.0 for .NET 11 alone.
Preserve the generated client and XML documentation package layout. Keep
the 24 generation inputs in source control and project references at 1.0.0. Align
the local EF CLI and required CI, retaining native SQLite and PostgreSQL tests.
Adopt the protected AgentRules #344 compiler bundle and the published
NotificationService.Contracts 2.0.0 client. After the owner release,
adopt DeliveryService.Contracts 2.0.0 for the recipient contact authority call.

## Capabilities

### New Capabilities

- `customer-sdk-distribution` defines the released SDK surface and local identity.

## Impact

Decision **extend**. [CustomerService #71](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/71)
owns branch `build/71-customer-net11-01a2babf` in `.worktrees/71-customer-net11-01a2babf`.
At 0b6cbfb8, project.props and Directory.Build.props override the shared target
for Contracts. Its version.json and registry 30983 agree on 1.13.0. The
project selects 24 generation inputs from 38 tracked schemas. No active
merge request owns this scope. The separate journal work stays untouched.

AdminGateway, McpGateway, StorefrontGateway, DeliveryService, OrderService,
PaymentService, SubscriptionService and NotificationService reference this
package. Their pins belong to the receiving owners. No wire, tenancy, privacy,
identity provider, event, database schema or production role changes.

[CustomerService #72](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/72)
extends this work on branch `build/72-customer-delivery2-01a2babf` in
`.worktrees/72-customer-delivery2-01a2babf`. At 0af6c587 the API still selects
Delivery 1.22.0 from lib/net10.0. The incoming SDK update preserves the
existing Customer package, local project identity and compiler binding.
