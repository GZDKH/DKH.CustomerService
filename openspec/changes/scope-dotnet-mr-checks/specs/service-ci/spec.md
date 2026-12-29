## ADDED Requirements
### Requirement: Scoped DKH.CustomerService checks
The MR pipeline SHALL use the pinned shared format and test selector, keeping blocking native reports and existing release gates.

#### Scenario: Changed C# file
- **WHEN** a detached MR has a verified diff with only an isolated C# edit
- **THEN** formatting is limited to changed C# files

#### Scenario: Native build
- **WHEN** the native job runs affected architecture checks
- **THEN** it builds independently to preserve required compiler evidence

#### Scenario: Unknown inputs
- **WHEN** build dependencies change
- **THEN** all tests remain required

#### Scenario: Current isolated class
- **WHEN** the existing isolated test file `ExperienceEntryTests.cs` changes without shared inputs
- **THEN** the selector identifies the affected unit class for the build job while the integration job still runs its full suite

#### Scenario: Mandatory native checks
- **WHEN** an isolated unit test edit qualifies for selection
- **THEN** build-test narrows the unit tests and integration-test still runs all native tests and verifies both compiler files
