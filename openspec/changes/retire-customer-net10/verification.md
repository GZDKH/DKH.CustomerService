# CustomerService #71 verification

Source baseline `0b6cbfb8180582bcb4b9519cb9b3ef823aff6ecd` with the proposed
SDK and tooling changes. [Issue #71](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/71)
tracks the final commit, CI and live evidence.

## Service and SDK

- Baseline MSBuild reported the old framework and C# 14 for Contracts.
  With the change it reports net11.0, C# 15 and 11.0-recommended.
  Both local version properties and the API dependency manifest retain 1.0.0.
- SDK 11.0.101 built the Release solution without warnings or errors.
  The formatter passed. After local tool restore, EF CLI 11.0.0 reported no
  pending changes for AppDbContext against the current migrations.
- Application.Tests passed 160/160. GitLab lint accepted both templates at
  Infrastructure 25f556b7. The integration job retains both tags, native
  admission, protected main execution and the two mandatory artifact checks.
- Pack an isolated copy in Release with `Version` and `PackageVersion` set
  to 2.0.0 as in the pinned publisher. Compare archive entries to the
  published 1.13.0 package after changing the framework directory to
  net11.0. Require one assembly, its XML documentation and a single
  net11.0 dependency group. Reject raw schema files.
- Compare every Protobuf item against the base commit. All 24 active
  inputs are unchanged. The 14 inactive sources remain excluded.
  Compare the 234 exported types and 24 serialized descriptor fingerprints
  against 1.13.0. The combined reference report SHA256 is
  `7efa9bc0b04e3e81698b1c219295009dc2c40a0d01042c0e19a8ab63b8970f55`.

## Client coverage

Use separate archives of AdminGateway, McpGateway, StorefrontGateway,
DeliveryService, NotificationService, OrderService, PaymentService and
SubscriptionService. Change only the central CustomerService.Contracts
version from 1.13.0 to 2.0.0. Add the candidate feed to normal sources
with an isolated cache, force restore and build each full Release solution.
Check each API's assets, dependency manifest and output DLL against the
actual package.

[The earlier rehearsal](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/71#note_175453)
passed all eight client builds. That trial included raw schema files. It
was never published. Repeat on the final commit with the original package
layout and record the archive hash and eight source revisions in issue #71.
Repeat again on the real registry package after publication.

## Compiler evidence

The first full integration run passed 465 of 507, with zero skips. All
42 failures originated at the Common package closure assertion in
CompilerCommonPackageInputAdmission.cs.txt, lines 454–459. Binding
`83fa421634763b6b773cce3731bbd43422c5c7f6627ac2c83f9900255867a2ba` passed
offline byte verification. That release requires a different framework for
the Customer project reference. The API assets correctly report project
1.0.0 for .NET 11 and Common 1.5.1. See
[the failure record](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/71#note_175004)
and [AgentRules #344](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/issues/344).

## Protected compiler binding and Notification

[AgentRules !1873](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/issues/344#note_175426)
landed at 637cef235da4ce78a90f574d7f7c8aa1558c04aa. Protected main 66273
passed and the owner completed cleanup. Compare the manifest SHA256
`f3a11bd67209ec4ecbc91d18a7f41a228e80b5a4e821685334bd233f50883c2d`
at the publisher and the recipient with the AgentRules bundle verifier.
All three engine members matched CommerceNetworkService protected commit
2eb669b15878e7513aeeb37fe015c3602b32711c byte for byte. The production
boundary kernel was already identical.

The incoming NotificationService.Contracts 2.0.0 archive from package 32179
has SHA256 `136e3d647d557d10e436a1a3ee1e68ef15febc9cad2426c31a2cc1a09627dc12`.
Its 95 public types and 16 protobuf descriptors matched version 1.7.0.
Only Notification changed in the seven resolved dependency graphs. The API
selected its net11.0 compile and runtime assets, local Customer 1.0.0 and
Common 1.5.1. DeliveryService.Contracts 1.22.0 supplied the assembly at the time
of the original Customer release.

Use physical paths for the private NuGet cache. A trial through the macOS
`/tmp` symbolic link correctly failed regular path validation. Resolve the
cache path before restore and rebuild the solution without incremental reuse.

The clean Release build with SDK 11.0.101 passed without warnings or errors.
The full run passed 160 application and 507 integration tests with zero
skips. Both required JSON artifacts were produced under the integration
project's obj/a71-customer57. Compiler evidence recorded 501 files.
Production roles matched the accepted manifest for all 88 operations with
no dispatch or analysis failures and zero findings. The formatter and EF
pending model check passed. Both required Infrastructure templates resolve
from 25f556b71ce1b80bf16c4740e932e94afbdbc653.

## Delivery client update for CustomerService #72

[CustomerService #71](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/71#note_175607)
delivered protected main 0af6c587 in pipeline 66298. Compare that baseline
with a Release build using a separate NuGet cache. Remove the candidate from
that cache before restore and use a fresh HTTP cache.

[Delivery pipeline 66354](https://gitlab.xnata.com/gzdkh/services/DKH.DeliveryService/-/pipelines/66354)
published [package 32248](https://gitlab.xnata.com/gzdkh/services/DKH.DeliveryService/-/packages/32248),
file 63046, from 81a805bbe7fd7d33eae69e51194cd6f799c7666c. The restored
archive matched SHA256 `c3ae6f870c1785cb49d92e408d5b460feae67ced036c4319c21b6e800b5c11c0`.
The single DLL and dependency group target net11.0. All 34 packaged schemas
matched both 1.22.0 and the owner commit byte for byte. The owner imports
resolve inside the package.

Compare the net11.0 targets in all seven project.assets.json files. Only
the API and integration tests changed their resolved package set. Both
selected Delivery 2.0.0 for compile and runtime, replacing 1.22.0. Their
deps.json entries point to lib/net11.0. Both output assemblies matched the
package DLL SHA256 `d6a9a696c2bddf7fd64c2f577d0f9e01245a24155656d67cbe8768af4cecde6c`.
Common stayed at 1.5.1. The two Platform IntegrationTesting packages at
1.0.2 still select lib/net10.0 in integration tests only. Their owner
release remains separate under Infrastructure #221.

Load each Delivery assembly against its corresponding API output and
compare the 313 exported types, public member signatures and hashes of 34
serialized file descriptors. The reports matched. Loading all 39 DKH
assemblies from the updated API output enumerated 3714 types and resolved
83 file descriptors, including 558 types and 34 descriptors from Delivery.
