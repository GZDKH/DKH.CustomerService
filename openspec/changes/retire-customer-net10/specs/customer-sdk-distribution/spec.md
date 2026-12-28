## Purpose

Distribute the Customer client for the supported framework and preserve the verified service build.

## ADDED Requirements

### Requirement: One SDK target

CustomerService.Contracts 2.0.0 SHALL ship only the net11.0 generated assembly, its net11.0 dependency group and unchanged owner schema inputs.

#### Scenario: Supported client restore

- **WHEN** a caller restores the published SDK
- **THEN** compile and runtime use the net11.0 client
- **AND** the packaged schemas match the project's Protobuf items byte for byte

### Requirement: Local project identity

The service SHALL retain local Contracts project version 1.0.0 independently of the packed version.

#### Scenario: Native integration verification

- **WHEN** integration tests evaluate the API build
- **THEN** the local Contracts project retains version 1.0.0 on net11.0
- **AND** both compiler evidence and production role evidence are mandatory
