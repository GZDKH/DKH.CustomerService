## Context

Server and test projects can move together. CustomerService #71 supersedes the initial client exception. CustomerTransportBoundaryTests verifies the immutable engine manifest and all member hashes before producing evidence.

## Goals / Non-Goals

Pin the SDK and images, preserve tenant boundaries and separate deletion, anonymization and export contracts. No changes to APIs, events, database schema, or engine admission rules.

## Decisions

Use the service framework for Contracts 2.0.0. Keep the local project identity 1.0.0. Use EF CLI 11.0.0 while retaining the existing EF Core and PostgreSQL provider pair, Platform dependencies and registrations. Preserve ReadyToRun, gRPC port 5010 and the non-root runtime. Use the Infrastructure template and temporary restore helper for each locked package cache mount. Retain both required integration artifacts.

## Risks / Trade-offs

The previous engine from CommerceNetworkService 98bd8279 read net10.0 assets and admitted Common through 1.2.5. The replacement uses the unmodified A7.1 v2 bundle from protected Commerce main 7b0d3d23, with Customer server inputs on net11.0 and Common 1.5.0. The engine derives the local Contracts input from the API restore graph. Full qualification requires the published AgentRules #313 binding and both Customer compiler artifacts. Keep all checks mandatory and the MR in Draft while evidence is missing. Roll back by restoring the previous image.
