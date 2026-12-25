# DKH.CustomerService dependency update for issue 66

- Platform 64013, !246 at `1367a82ee7a888d5817ccb03801570c4d20042e1`
- Platform 64387, !247 at `cd913b25a9476d29ff2e81b32e93c988ed121b68`

The second update retains the first and raises Authentication.Keycloak
from 1.9.1 to 1.9.2. The package file matches the second bot commit byte for byte.

The staged dependency check verified 38/38 internal packages, compiled the
consumer and compared 4 assemblies against the baseline.

Job 263273 rejected the Common compiler package publication. Preserve the
negative architecture checks. The test compiler must use an independently
reviewed A71 bundle from the accepted CommerceNetworkService source.
Package validation alone cannot qualify this update for merge.

## Compiler input

The pinned v2 manifest comes from [AgentRules !1841](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/merge_requests/1841)
at `749c40fe374a90410c89f19496f12fa7f1d25125`. Its SHA-256 is `83fa421634763b6b773cce3731bbd43422c5c7f6627ac2c83f9900255867a2ba`.
The three test-only sources are exact copies of the protected
[Commerce !377](https://gitlab.xnata.com/gzdkh/services/DKH.CommerceNetworkService/-/merge_requests/377)
revision `7feb11a3a5d0ce8c5bb54026b0dacb1bfe7c236d`. The receiver verifies the manifest and member digests.
