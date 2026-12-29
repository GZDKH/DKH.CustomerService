## Context
One native target belongs to the solution. The two checks use the same repository layout.

## Goals / Non-Goals
Check changed C# inputs and affected tests. Keep real native tests and TRX verification. No runtime, SDK package or deployment changes.

## Decisions
Architecture tests inspect compiler evidence from other projects. The test output alone cannot provide that evidence. The native job always runs the full suite for compiler receipts. Unit selection still applies in build-test. Verify the existing class-level selector against `tests/DKH.CustomerService.Application.Tests/ExperienceEntryTests.cs`.

Use the existing test ownership rules. Keep the entire native suite when shared application changes affect every test project.

## Risks / Trade-offs
The native job still builds independently. Compare total runner usage and wall time separately. Uncertain inputs retain full coverage.

## Migration Plan
Check CI Lint, verify native reports and compare job durations. Revert the CI changes together to roll back.
