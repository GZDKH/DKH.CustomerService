## Why
DKH.CustomerService can run formatting and tests outside the affected scope of a narrow merge request.

## What Changes
Integrate the existing shared .NET service template from Infrastructure !1063 at `abacf1f7a8d01c7c4408607cf565bfe9bb75784a`.
Keep existing pipeline admission, package sources, native reports and release gates.
Architecture tests inspect compiler evidence from other projects. The test output alone cannot provide that evidence. The native job always runs the full suite for compiler receipts. Unit selection still applies in build-test.

## Discovery
The existing jobs in `.gitlab-ci.yml` use Infrastructure. The pinned template already supplies the selector and formatter. Integrate those jobs without adding a local implementation.
Owner: gzdkh/services/DKH.CustomerService#73. Base: `f6e5d5a1346346c77bd208048049f047fa1331f9`.
Branch: `perf/73-impact-01a2adf1`. Worktree: `.worktrees/perf-73-impact-01a2adf1`.

## Capabilities
### New Capabilities
- `service-ci` for scoped MR verification.

## Impact
Test selection and CI only. No runtime, package or data change.
