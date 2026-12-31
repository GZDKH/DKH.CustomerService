## Why
A change to the CI entrypoint does not itself change the DKH.CustomerService
application or the packages used by its consumers.

## What Changes
Integrate the shared release guard. Validate the actual changed paths.
Preserve required checks and the ordinary release graph for other inputs.

## Discovery
Decision: integrate. The existing pipeline in `.gitlab-ci.yml` at
f453fe4d07ccb575a76c78763917463065afddf5 uses shared .NET jobs. Add the include at
`.gitlab-ci.yml:15` from DKH.Infrastructure@e5fe09d7f1211500a9903a5dd9f3fb2b78c02dd4.
The release eligibility contract is in `specs/ci-only-release/spec.md`.
Only gzdkh/services/DKH.CustomerService#78 changes here. The template owner is
gzdkh/infra/DKH.Infrastructure#250. Branch `perf/78-impact-01a2adf1`,
worktree `.worktrees/perf-78-impact-01a2adf1`.

## Capabilities
### New Capabilities
- `ci-only-release` controls eligibility for a release on main pushes.

## Impact
Non-goals include changing service code, deployment targets, SDK
versions, existing manual release gates or test coverage.
