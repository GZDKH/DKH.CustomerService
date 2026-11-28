# DKH.CustomerService

<!-- BEGIN REQUIRED-READING -->

Before GZDKH work, read `agents/DKH.AgentRules/AGENTS.md` and
`agents/DKH.AgentRules/rules/codex/triggers.md`; open further rules only when
triggered. Resolve these paths from the GZDKH workspace root. For a linked or
external worktree, locate that root among the ancestors of the path returned by
`git rev-parse --path-format=absolute --git-common-dir`, not the worktree directory.

<!-- END REQUIRED-READING -->

Owns customer profiles, addresses and preferences. Preserve storefront tenancy
and the separate customer deletion/anonymization/export contracts; a soft-delete
flag is not proof that a privacy export or erasure workflow has completed.

For setup or current verification commands, read `README.md` and the actual
project manifests/CI.
