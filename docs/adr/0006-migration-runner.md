# 0006. Database migration runner

Date: 2026-12-10 · Status: **Proposed**

Closes the open half of assumption A4 (`KNOWN-GAPS.md`) and the "Database migrations" item in `DEPLOYMENT.md`. Builds on ADR 0005 (SQL conventions). Nothing is installed and the database is not changed until this ADR is accepted.

## Context

- Migrations are forward-only, plain T-SQL files in `db/migrations/` named `NNNN_description.sql`, split into batches with `GO` (`AGENTS.md`, ADR 0005). `0001_initial.sql` manages its own transaction (`BEGIN TRANSACTION` ... `COMMIT TRANSACTION` across batches, `XACT_ABORT ON`).
- `0001_initial.sql` was applied by hand with `sqlcmd -b` on 2026-12-10 to the local `VirtualArboretum` database (SQL Server 2025 in Docker, SIMPLE recovery). Nothing records that it ran.
- Stack is .NET 10 (still to confirm, A1). No solution or project exists yet. Colin already maintains PowerShell scripts for the container (`scripts/`).
- What the runner must do:
  1. Apply pending scripts in file-name order, stop on the first error.
  2. Record each applied script in a journal table in the database.
  3. Adopt the existing database without re-running 0001 (baseline), while a fresh database (CI, a new machine, a restore test) still runs 0001 from scratch.
  4. Run the same way locally, in CI and on the eventual host, with no cloud-only dependency.
  5. Pass the one-person test: small, boring, nothing to babysit.
- Nice to have: detect a script that was edited after it was applied; a `snake_case` journal name that matches ADR 0005; a dry run that lists what would run.

## Options

Versions checked 2026-12-10.

| Option | For | Against |
| --- | --- | --- |
| **A. DbUp** (`dbup-sqlserver` 7.2.0, .NET Standard 2.0) in a small console project | Plain SQL files as they are now, no renames. Splits on `GO`. Journal table name is configurable (`dbo.schema_version`). Default is no wrapping transaction, so 0001's own transaction works unchanged. Widely used, long-lived, one NuGet package. `MarkAsExecuted()` gives a baseline. Same exe runs locally, in CI and on the host; can later run at API start-up if wanted. `GetScriptsToExecute()` gives a dry run. | Needs a small project to own (about 60 lines of C#). No checksum: an edited, already-applied script is silently ignored (mitigated by the forward-only rule and a cheap CI check, see Consequences). Journal holds script name and time only. Variable substitution (`$name$`) is on by default and must be switched off or kept in mind. |
| **B. grate** (2.3.0, .NET tool; successor to RoundhousE) | No project to write: `dotnet tool` CLI. Plain SQL. Hashes every script and warns or fails when an applied one changes. Built-in `--baseline` flag. Can create the database. Actively released (Nov 2026). Good CI story. | Opinionated folder model (`up/`, `views/`, `sprocs/`, run-after-create ...) that we would map onto `db/migrations/`. Creates its own `grate` schema with PascalCase tables, against ADR 0005 naming. Smaller project, maintained by a few people; 2.x reshuffled packages recently. More concepts than we need. |
| **C. Flyway** (Redgate, Community edition) | Mature, checksums, `baseline` command, `info` and `validate` commands, supports SQL Server 2025. Docker image for CI. | Needs a JRE (bundled in the CLI) beside the .NET stack. Requires renaming files to `V0001__initial.sql` (double underscore). Journal `flyway_schema_history`. Redgate has moved features between free and paid editions more than once, which is churn one person has to track. |
| **D. EF Core migrations** | Comes with EF Core if the app uses it. Migration bundles for deployment. | Migrations are C# classes generated from a model, not hand-written SQL files; the schema is SQL-first (ADR 0005), with triggers, check constraints and `json` columns written by hand. We would wrap SQL in `migrationBuilder.Sql()` and fight the model snapshot. Ties the schema to a data-access choice that is not made. Poor fit. |
| **E. Own sqlcmd runner** (PowerShell, about 100 lines) | No new dependency. Same tool that already applied 0001. Exactly our conventions: `snake_case` journal, SHA-256 checksum, baseline switch. | We own every edge case: recording the journal row atomically with the script, error handling, quoting, CI on Linux (pwsh + sqlcmd install). Easy to write, easy to get subtly wrong, and nothing like it is reusable elsewhere. |

### One-person test

| Option | Build | Run | Maintain |
| --- | --- | --- | --- |
| A. DbUp | Small (one console project) | `dotnet run` or one exe | Low: one package, stable API |
| B. grate | None | `dotnet tool run grate ...` | Low to medium: track its releases and folder model |
| C. Flyway | None | CLI with bundled Java | Medium: second runtime, edition changes |
| D. EF Core | Medium | Bundle or CLI | Medium to high: model snapshot vs. hand SQL |
| E. Own runner | Small to medium | `pwsh` script | Medium: all bugs are ours |

All five pass in the narrow sense. A and B are the cheapest to live with.

## Recommendation

**A. DbUp**, in a console project `src/VirtualArboretum.Migrations`, reading scripts from `db/migrations/` on disk.

- It keeps the migration files exactly as they are and keeps everything in .NET.
- It is the most widely used and least opinionated choice, so it is the least likely to need replacing.
- The gap that matters, no checksum, is closed cheaply (below). If Colin prefers checksums built in and no project to own, **B. grate** is the runner-up; the trade is its folder model and `grate.*` PascalCase tables.

Proposed shape (written only after acceptance):

- `dbo.schema_version` journal via `JournalToSqlTable("dbo", "schema_version")`. Its `Applied` column is DbUp's local-time `datetime`. Accepted 2026-12-10 (Colin) as an exception to ADR 0005's UTC `datetimeoffset` rule: the table is DbUp-owned tooling metadata that the core never reads (closes G8).
- `WithScriptsFromFileSystem("db/migrations")`, ordered by file name; `WithoutTransaction()` (scripts own their transactions, as 0001 does); variable substitution off; log to console; exit code non-zero on failure.
- Commands: default (apply pending), `--dry-run` (list pending), `--baseline` (mark all current scripts as applied without running them).
- Connection string from user secrets locally and an environment variable in CI and on the host (`DEPLOYMENT.md` configuration rule).

### Baselining 0001

1. Take a backup of `VirtualArboretum` (or a container volume snapshot) first.
2. Run `--dry-run`: it must list exactly `0001_initial.sql` as pending.
3. Run `--baseline`: DbUp creates `dbo.schema_version` and records `0001_initial.sql` as applied, without executing it.
4. Run `--dry-run` again: nothing pending.
5. Prove the fresh path once: run the runner against a new, empty scratch database and check that the six tables, four triggers and constraints match the local database, then drop the scratch database. This is also what CI does on every run.

## Consequences

- New project and dependency (`dbup-sqlserver`), recorded in `ARCHITECTURE.md` per `AGENTS.md`. It is tooling, not feature code, so it does not wait on an approved spec section; Colin to confirm that reading.
- Forward-only becomes enforceable: a change to an applied script is not picked up. Guard: a CI step that fails if any already-committed file in `db/migrations/` changes (a `git diff` check once the folder is a git repository; the folder is not one yet).
- `DEPLOYMENT.md` local development and release steps call the runner instead of `sqlcmd`. `sqlcmd -b` stays documented as the manual fallback.
- CI (when it exists) starts a SQL Server 2025 container, runs the runner on an empty database, then runs tests.
- `KNOWN-GAPS.md` A4 closes on acceptance; `HANDOFF.md` next-up item 1 is done.
- If B is chosen instead: no project; add a `grate` tool manifest, map `db/migrations/` as the `up` folder, accept the `grate` schema as an exception to ADR 0005 naming, and baseline with `--baseline`.
