## Purpose

Distribute the Customer client for the supported framework and preserve the verified service build.

## ADDED Requirements

### Requirement: One SDK target

CustomerService.Contracts 2.0.0 SHALL ship the generated net11.0 assembly, XML documentation and matching dependency group without raw protobuf files.

#### Scenario: Supported client restore

- **WHEN** a caller restores the published SDK
- **THEN** compile and runtime use the net11.0 client
- **AND** no raw schemas are present in the package
- **AND** all 24 active protobuf inputs match the base commit byte for byte
- **AND** generated descriptors and the public client API match version 1.13.0

### Requirement: Local project identity

The service SHALL retain local Contracts project version 1.0.0 independently of the packed version.

#### Scenario: Native integration verification

- **WHEN** integration tests evaluate the API build
- **THEN** the local Contracts project retains version 1.0.0 on net11.0
- **AND** both compiler evidence and production role evidence are mandatory

### Requirement: Verified compiler and incoming SDK

The service SHALL use the immutable AgentRules #344 v2 compiler binding in integration tests and NotificationService.Contracts 2.0.0 in its runtime graph.

#### Scenario: Verify actual service inputs

- **WHEN** the service and native integration suite run on .NET 11
- **THEN** the compiler verifies the published Commerce 2eb669b1 bundle and Common 1.5.1
- **AND** the API selects the net11.0 Notification client for compile and runtime

### Requirement: Delivery contact authority client

The API SHALL use the published DeliveryService.Contracts 2.0.0 client for RevalidateRecipientContactScopeAsync without changing the protocol.

#### Scenario: Load the published Delivery client

- **WHEN** the API and integration tests restore and build
- **THEN** compile and runtime select the net11.0 Delivery assembly from version 2.0.0
- **AND** its public client signatures, 34 schemas and serialized file descriptors match version 1.22.0
- **AND** the service loads the client types and protobuf descriptors with Common 1.5.1
