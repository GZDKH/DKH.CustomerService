# Contributing to GZDKH

Thank you for your interest in contributing to the GZDKH ecosystem! This guide covers the workflow, conventions, and quality standards for all repositories.

> **Russian version:** [CONTRIBUTING.ru.md](CONTRIBUTING.ru.md)

## Table of Contents

- [Getting Started](#getting-started)
- [Development Workflow](#development-workflow)
- [Commit Convention](#commit-convention)
- [Branch Naming](#branch-naming)
- [Merge Request Process](#merge-request-process)
- [Quality Gates](#quality-gates)
- [Code Style](#code-style)
- [Project Board](#project-board)

## Getting Started

Open the project in [GitLab](https://gitlab.xnata.com/gzdkh) and read its `AGENTS.md` and `README.md`.
For changes, find or create an [issue](#project-board) in the repository that owns the code.

## Development Workflow

1. Check existing assignments, branches and open MRs. Record the executor, scope and acceptance criteria in the issue.
2. Create a dedicated [branch](#branch-naming) from current `origin/main`. Lease and link the worktree in the issue before editing.
3. Implement the change, run [focused checks](#quality-gates) and review the staged diff.
4. Include the full GitLab issue reference in the [commit](#commit-convention) body and the [Draft MR](#merge-request-process) description.
5. Link the MR from the issue. Update the same MR as you address feedback.

## Commit Convention

We use [Conventional Commits](https://www.conventionalcommits.org/) v1.0.0:

```
<type>(<scope>): <summary>
```

### Types

| Type | Description |
|------|-------------|
| `feat` | New feature |
| `fix` | Bug fix |
| `refactor` | Code change that neither fixes a bug nor adds a feature |
| `chore` | Maintenance, dependencies, configuration |
| `docs` | Documentation only |
| `test` | Adding or updating tests |
| `build` | Build system or external dependencies |
| `ci` | CI/CD pipeline changes |
| `perf` | Performance improvement |
| `revert` | Reverting a previous commit |

### Rules

- Use imperative mood: "add feature" not "added feature"
- Maximum 72 characters for the summary line
- Scope should match the affected area (e.g., `products`, `auth`, `docker`)
- One logical change per commit

### Examples

```
feat(products): add bulk import endpoint
fix(auth): handle expired token refresh
refactor(grpc): migrate to typed clients
docs(api): update OpenAPI descriptions
chore(deps): upgrade DKH.Platform to 2.1.0
```

## Branch Naming

```
<type>/<issue-number>-<short-description>
```

### Examples

```
feat/123-product-import
fix/456-token-refresh
refactor/789-typed-grpc-clients
```

## Merge Request Process

1. Open a Draft MR targeting `main` with a Conventional Commits title. Describe the change, checks and remaining limitations.
2. Use `Refs gzdkh/<group>/<project>#<number>`. Use `Closes` only when the issue can close at merge time.
3. Complete [source qualification](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/main/docs/runbooks/source-publication.md) before marking the MR Ready. Respect manual holds.
4. Merge requires authorization, at least one independent approval and successful mandatory CI on the current commit. Follow any stricter project requirements.
5. After authorized squash merge, verify the `main` pipeline and required runtime evidence. Record the outcome in the issue.

## Quality Gates

Run focused project checks during development. Complete all required checks for the change before submitting the finished work for review.
Successful source publication to a Draft MR does not prove full qualification.

Find the applicable commands and stages in `README.md`, `.gitlab-ci.yml` and the shared
[.NET](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/main/rules/dotnet/build-gates.md) and
[Next.js](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/main/rules/nextjs/build-gates.md) guidance.

## Code Style

### .NET

- Follow `.editorconfig` rules (4 spaces, file-scoped namespaces)
- PascalCase for public members, `_camelCase` for private fields
- One type per file
- See [agents-dotnet.md](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/main/profiles/agents-dotnet.md) for full rules

### Next.js / React

- TypeScript strict mode
- 2-space indentation, single quotes
- PascalCase for components, camelCase for utilities
- Feature-Sliced Design architecture
- See [agents-nextjs.md](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/main/profiles/agents-nextjs.md) for full rules

## Project Board

Use **Issues** and **Issue boards** in the owning GitLab project.
See the [shared workflow](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/blob/main/rules/codex/plan-lifecycle.md) for cross-repository changes.

### Issue Creation

```
<type>(<scope>): <description>
```

### Labels

| Label | Description |
|-------|-------------|
| `type:feature` | New functionality |
| `type:bug` | Something isn't working |
| `type:refactor` | Code improvement |
| `type:chore` | Maintenance |
| `type:docs` | Documentation |

## Architecture Documentation

For detailed architecture decisions, service profiles, and design guidelines, see the [DKH.Architecture](https://gitlab.xnata.com/gzdkh/libraries/DKH.Architecture) repository.

## Questions?

If you have questions about contributing, please open a discussion in the relevant repository or contact the maintainers.
