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
  to 2.0.0 as in the pinned publisher. The pre-commit NuGet archive SHA256
  was `80fba7b8755fe0d6ba8a920b4cdd0aa3f4cae5be193a3213d551bee576d70f40`.
  It contains one net11.0 assembly and dependency group. Its 24 schemas
  match the generated inputs byte for byte, including all customer imports.
  The 14 other files remain outside the generator and package.

## Client coverage

Use a separate archive of each protected main revision below. Replace only
the central CustomerService.Contracts version from 1.13.0 to 2.0.0. Add the
candidate feed to normal sources with an isolated package cache, force
restore and build the full Release solution. Inspect each API's assets,
dependency manifest and output assembly against the actual package.

| Repository | Main revision |
| --- | --- |
| DKH.AdminGateway | 1d603d11bcec1a2aeba3590a22488e11d9765dc0 |
| DKH.McpGateway | 70fa57f55bd6bd156f35648a2d9727cffb50e0f6 |
| DKH.StorefrontGateway | 461049714ec2f486307867a823e5001be5ea2766 |
| DKH.DeliveryService | 3f2b8b6319c775bcdf43726e584192cbaddfb1a4 |
| DKH.NotificationService | d7f49877083ed0ad9653055c45ecbbc36c7bfcf8 |
| DKH.OrderService | f565a499b42f147c20550fa057b3f9fb08c51e97 |
| DKH.PaymentService | 522bc0f1819ae386ec64e0165c27057575325a71 |
| DKH.SubscriptionService | 80f026f458fdb34444b06a5555d4da3a5a44a5ef |

All eight solutions built. The direct project references and API manifests
selected lib/net11.0 for compile and runtime. All API copies matched the
packed DLL SHA256 `bdd0c9a519195a23b5669cee3153aebba4050023bfefe75cefa1b7f56a6baa2c`.
PaymentService reported NU1903 for its YamlDotNet 16.3.0 test dependency.
No consumer repositories were edited.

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
