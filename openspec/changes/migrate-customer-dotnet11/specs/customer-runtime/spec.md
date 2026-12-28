## ADDED Requirements

### Requirement: Customer runtime and consumer compatibility

The customer service SHALL run on .NET 11 while preserving current client contracts and mandatory transport evidence.

#### Scenario: Build

- **WHEN** a contributor or CI builds the solution
- **THEN** SDK 11.0.101 uses net11.0, C# 15 and recommended analyzers 11 for service, tests and Contracts

#### Scenario: Released client

- **WHEN** the Contracts project is packed for release
- **THEN** version 2.0.0 contains the .NET 11 assembly and XML documentation without raw protobuf files
- **AND** the 24 generation inputs and their compiled descriptors are unchanged

#### Scenario: Runtime

- **WHEN** the API image builds and starts
- **THEN** both restores use temporary authentication, ReadyToRun is preserved and the non-root service runs on ASP.NET Core 11.0.1

#### Scenario: Evidence missing

- **WHEN** the accepted compiler engine cannot produce evidence for the current Customer API
- **THEN** qualification remains blocked until the full native suite passes and produces both compiler and production role evidence
