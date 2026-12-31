## ADDED Requirements

### Requirement: Release eligibility
The service SHALL retain mandatory checks and omit repeated releases on validated CI-only pushes to main.

#### Scenario: Only CI and approved evidence changed
- **WHEN** a main push with a known base changes the entrypoint and only approved evidence
- **THEN** validate the diff without publishing contracts or images, deploying or running a production smoke check

#### Scenario: Application inputs
- **WHEN** a push includes a change to the application or build inputs
- **THEN** preserve the original release and manual approval rules
