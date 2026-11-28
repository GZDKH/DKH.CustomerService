# DKH.CustomerService

<!-- BEGIN REQUIRED-READING -->

Before GZDKH work, read `agents/DKH.AgentRules/AGENTS.md` and
`agents/DKH.AgentRules/rules/codex/triggers.md`. Use the GZDKH workspace
supplied for the task if it contains both files. Otherwise search the ancestors
of `git rev-parse --path-format=absolute --git-common-dir` for both files.
If neither location contains both files, ask for the GZDKH workspace path.
Open further rules only when triggered.

<!-- END REQUIRED-READING -->

Owns customer profiles, addresses and preferences. Preserve storefront tenancy
and the separate customer deletion/anonymization/export contracts; a soft-delete
flag is not proof that a privacy export or erasure workflow has completed.

For setup or current verification commands, read `README.md` and the actual
project manifests/CI.
