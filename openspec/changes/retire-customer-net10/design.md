# Design

## Context

The project reference is an input to the Customer A7.1 native checks. The
registry package has an independent release lifecycle controlled by version.json.

## Decisions

Remove the framework, language and analyzer exceptions. Keep the 1.0.0
project identity for the API. Pass 2.0.0 to the release pack command only.
Retain the 1.13.0 package layout with the framework directory updated
to net11.0. The 24 active Protobuf items remain generation inputs only.
Verify their source bytes and compiled descriptors without publishing raw
schemas or their comments. Keep the 14 inactive schemas excluded.

Infrastructure 25f556b7 supplies SDK 11.0.101 and the same preinstalled
SQLite native image. Use its EF CLI 11.0.0 locally too. Retain the existing
EF Core 10.0.16 and Npgsql provider 10.0.4 until a verified pair replaces them.

Use the published NotificationService.Contracts 2.0.0 assembly in the
Infrastructure project. Require the same generated API and descriptors as
1.7.0. Use DeliveryService.Contracts 2.0.0 from the protected owner release
in the API and integration tests. Compare the selected compile and runtime
assets, public client signatures, schemas and serialized file descriptors
against 1.22.0. Preserve the existing recipient contact authorization call
and its actor and storefront checks. This consumer update requires no new
Customer package version.

## Risks and rollout

Check every direct consumer in isolated archives. Use the protected test-only engine from
[AgentRules #344](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/issues/344#note_175426)
without modifying its files. Verify the pinned manifest and all three
members against Commerce 2eb669b1. Keep the existing native tags and
protected main checks. No
release if either compiler artifact is missing. Keep the prior image and
package available for rollback. Do not overwrite an existing publication.
