## ADDED Requirements

### Requirement: Customer runtime and consumer compatibility

The customer service SHALL run on .NET 11 while preserving current client contracts and mandatory transport evidence.

#### Scenario: Build

- **WHEN** a contributor or CI builds the solution
- **THEN** SDK 11.0.101 uses net11.0, C# 15 and recommended analyzers 11 for server and test projects and net10.0, C# 14 and recommended analyzers 10 for Contracts

#### Scenario: Existing client

- **WHEN** the Contracts project is packed locally
- **THEN** version 1.13.0 retains its .NET 10 asset and unchanged protobuf definitions

#### Scenario: Runtime

- **WHEN** the API image builds and starts
- **THEN** both restores use temporary authentication, ReadyToRun is preserved and the non-root service runs on ASP.NET Core 11.0.1

#### Scenario: Evidence missing

- **WHEN** the accepted compiler engine cannot produce evidence for the current Customer API
- **THEN** qualification remains blocked until the full native suite passes and produces both compiler and production role evidence
