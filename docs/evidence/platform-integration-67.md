# Platform package integration

[gzdkh/services/DKH.CustomerService#67](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/67) records the integration of the following package updates into `5857b871cd80ed1f6fb5d623f0ae5be498104d47`. Each branch contains a single commit that changes only package versions. The target already contains each requested version or a later one.

Each merge preserves the target tree. The SHA-256 of `Directory.Packages.props` is `f4191c6ae47a94d06b032afddf8098f1333cb76effbaedc73339fe52a3451ff8`. The table identifies the exact commits for independent checks with `git diff <parent> <head> -- Directory.Packages.props`. Verify ancestry on the integration branch with `git merge-base --is-ancestor <head> HEAD`.

This record covers source integration only. The original Platform publishers retain their own verification requirements.

| MR | Parent | Head | Pins | Resolution |
| --- | --- | --- | ---: | --- |
| [!240](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/merge_requests/240) | `33448fb3adeeefa57fcf0fff93f09bf65552a91f` | `cee66a829d18d491bfcfea4a1ca0c719357ae05b` | 1 | Identical merge result |
| [!241](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/merge_requests/241) | `39c13d0f6ca880cb97e45daaffffbe010a1fabeb` | `3bc77ad7eb919479253a824773a80268e4e8dab0` | 4 | Identical merge result |
| [!242](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/merge_requests/242) | `d8854f39aafb13a0fcb98f54e0b18962c99c1669` | `932db540a285e7db45f519e40a5faaadf56f8e31` | 7 | Identical merge result |
| [!243](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/merge_requests/243) | `39c13d0f6ca880cb97e45daaffffbe010a1fabeb` | `73ef02358d440c06c74e2717a1bd6d82c1ce3899` | 5 | Retained current pins on conflict |
| [!245](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/merge_requests/245) | `d8854f39aafb13a0fcb98f54e0b18962c99c1669` | `cb7db56683576cf4dbd07cdf6b4c55143e7521c8` | 6 | Identical merge result |

## Version comparison

Each row lists a package, the highest version requested across these commits and the version retained on the integration branch.

| Package | Highest requested | Retained |
| --- | --- | --- |
| `DKH.Platform` | 1.10.0 | 1.10.0 |
| `DKH.Platform.Authorization.ResourceAccess.Contracts` | 0.5.1 | 0.5.1 |
| `DKH.Platform.DataExchange` | 1.6.2 | 1.6.2 |
| `DKH.Platform.Grpc` | 1.6.2 | 1.6.2 |
| `DKH.Platform.Grpc.Common` | 1.5.1 | 1.5.1 |
| `DKH.Platform.RabbitMq` | 1.5.1 | 1.5.1 |
| `DKH.Platform.Telemetry` | 1.4.1 | 1.4.1 |
