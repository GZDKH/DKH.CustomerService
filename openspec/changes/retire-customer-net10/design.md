# Design

## Context

The project reference is an input to the Customer A7.1 native checks. The
registry package has an independent release lifecycle controlled by version.json.

## Decisions

Remove the framework, language and analyzer exceptions. Keep the 1.0.0
project identity for the API. Pass 2.0.0 to the release pack command only.
Use the existing Protobuf items as package entries so legacy schemas outside
the generation set cannot become new package inputs.

Infrastructure 25f556b7 supplies SDK 11.0.101 and the same preinstalled
SQLite native image. Use its EF CLI 11.0.0 locally too. Retain the existing
EF Core 10.0.16 and Npgsql provider 10.0.4 until a verified pair replaces them.

## Risks and rollout

Check every direct consumer in isolated archives. Preserve the existing
compiler fixtures, mandatory native tags and protected main checks. No
release if either compiler artifact is missing. Keep the prior image and
package available for rollback. Do not overwrite an existing publication.
