# AGENTS.md

Instructions for AI coding agents (and humans) working in this repository. Read this before making any change.

## Read first

1. `docs/HANDOFF.md` is ground truth for current status. It outranks anything a chat or agent assumes. Colin uploads it to the Claude project periodically, so keep it current and self-contained.
2. `docs/SPEC.md` defines what is in scope. If it is not in the spec, it is not in scope.
3. The settled decisions table in `docs/ARCHITECTURE.md` (copied from the original handoff) is the do-not-relitigate list.

## Working rules

These mirror how Colin already runs DaviForm and the framework, so the project starts with the same discipline.

- **Design before implementation.** No production code is written for a feature until its section of `docs/SPEC.md` is approved (marked `Status: Approved`).
- **Surface, don't settle.** A scope question raised mid-task is written into `docs/KNOWN-GAPS.md` and raised with Colin. It is never resolved quietly in code.
- **Settled decisions stay settled.** They are not reopened without a reason. A change to one needs an ADR in `docs/adr/` that records the reason, and the table in `docs/ARCHITECTURE.md` is updated to match.
- **Options before recommendations.** A contested choice gets a for/against table (in an ADR) before a decision.
- **One-person test.** Before adding a feature, dependency or service, ask whether one person can build, run and maintain it. If not, flag it.
- **Versioned documents.** Bump the spec version and add a `CHANGELOG.md` entry for every substantive change to the spec or architecture.
- **Update the handoff.** End every working session by updating `docs/HANDOFF.md`.

## Architecture guard rails

- The plant core depends only on the **environment port**. It must never reference the database, HTTP, the world clock implementation, H3 or any adapter directly.
- The world clock **gates** the biological clock. It never sets the biological rate directly.
- A visit to another arboretum is a **read-only query**, never a command.
- No cloud-only dependencies (managed queues, proprietary serverless, etc.).

## Code conventions (assumed, confirm)

| Area | Convention |
| --- | --- |
| C# | .NET 10, nullable reference types on, warnings as errors, file-scoped namespaces, `PascalCase` types/members, `_camelCase` private fields |
| Tests | xUnit, one test project per production project, deterministic: inject clocks and random sources, never call `DateTime.Now` or `Random.Shared` in the core |
| SQL | SQL Server 2025, forward-only numbered migrations in `db/migrations/` (`NNNN_description.sql`), applied by `src/VirtualArboretum.Migrations` (DbUp, ADR 0006); never edit an applied script. `snake_case`, singular table names, `dbo` schema, UTC `datetimeoffset` (ADR 0005). Lookup (reference) tables: natural `code` key, `name`, `description`, `sort_order` in steps of 10 (10, 20, 30...) so rows can be inserted between; changed only by migrations (ADR 0011) |
| TypeScript | `strict` mode, ES modules, no `any` without a comment explaining why |
| CSS | Custom properties for theme tokens, no framework until one is justified in an ADR |
| Commits | Conventional Commits (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`) |

## Build and test

```
dotnet build     # warnings are errors
dotnet test      # builds, then runs every test
```

For the page, in `web/` (once `npm install` has run):

```
npm run typecheck
npm test
npm run dev      # needs the API on port 5000; /preview/ shows the drawing in every state without it
npm run build    # typechecks, then writes the page to the API's wwwroot
```

Run the `dotnet` commands from the repository root (`VirtualArboretum.slnx`). `global.json` selects the test runner; no SDK version is pinned. The database tests need `VIRTUALARBORETUM_TEST_SERVER`, a connection string to a SQL Server 2025 where they may create and drop their own database; without it they are skipped. A new environment adapter must pass `tests/Shared/EnvironmentContractTests.cs` (ADR 0019).

## Don't

- Don't add features from later phases to Phase 1 code "while you're there".
- Don't introduce a new dependency without noting it in `docs/ARCHITECTURE.md`.
- Don't edit the archived original handoff (`docs/archive/Virtual Arboretum — Project Handoff.md` and `.pdf`). It is the source record; its content now lives in the guidance documents.
