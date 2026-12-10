# 0005. One-plant persistence schema

Date: 2026-12-09 · Status: **Accepted** 2026-12-09 (Colin) · Catalogue point amended by ADR 0012 (catalogue versions loaded into tables; genome references its version)

Answers `SPEC.md` §8 (Persistence) for Phase 1 and sets the shape of the first migration (`db/migrations/0001_initial.sql`). Builds on ADRs 0001 to 0004. No migration is written until this ADR is accepted.

## Context

What the accepted ADRs already require the database to hold:

| Source | Requirement |
| --- | --- |
| ADR 0001 | Plant state *as of* a world time on the step grid (`state_as_of`); append-only care-event log as the input to catch-up; `next_event_at` / `next_event_kind` for notices; a stage-transition history for the gardener (Spec §7); row version for concurrent reads and writes; seed for the random source |
| ADR 0002 | Accumulated biological age stored, not derived; pace lives in the genome; optionally the factor in effect at each checkpoint |
| ADR 0003 | Genome as the canonical readable string with format version and hash; genes not split into rows; catalogue is a file in the repository, not a table |
| ADR 0004 | No new genome storage for novel traits; somatic sports (one branch mutates) must be storable; optional trait-discovery record |

What is still open and must not be baked in: the care actions (G4), health and neglect values (Spec §4.1), the gene list (G3) and the final stage list (A6). The schema has to survive those being decided without a migration for every tuning change.

Out of scope for this migration: notices (ADR 0001 defers the `notice` table until notices are specified), parentage (Phase 3), seed bank (W6), regions and other gardeners (Phase 4).

## Decision 1: where the plant's evolving state lives

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. All typed columns** | One column per state value (stage, age, vigour, hydration, nutrients, ...) | Every value queryable and constrained | §4 is still TBD, so every care or health rule change needs a migration. Many columns are read only by the core |
| **B. One state document** | `plant` row holds ids plus a JSON blob for everything | Core owns its own shape; no migrations while tuning | The in-process notice job, lists and history screens can't query stage or `next_event_at` without parsing JSON |
| **C. Hybrid (recommended)** | Typed columns for what the database or host must query or index (stage, alive, biological age, `state_as_of`, `next_event_at/kind`, sport flag); everything else in a versioned JSON `state` document the core reads and writes | Queries stay plain SQL. Tuning §4 needs no migration. A `state_format_version` lets the core upgrade old documents on load | Two places for state; rule: a value gets a column only when something outside the core needs it |

## Decision 2: where the genome lives

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. Inline on the plant** | `plant.genome`, `genome_format_version`, `genome_hash` | Simplest; exactly what ADR 0003 sketched | Somatic sports give one plant a second genome, which needs somewhere to go anyway. Phase 3 parentage would point at plants, not genomes |
| **B. Immutable `genome` table, keyed by hash (recommended)** | Genomes are values: written once, never updated, unique on `hash`. A plant points at its germline genome; a sport points at its branch genome | A genome's identity is its hash (as ADR 0003 wants for share codes and lineage). Sports and Phase 3 parentage reuse it. Two plants from the same founder share one row | One extra join. Unused genomes are not cleaned up (they are small, and keeping them is useful for lineage) |

## Decision 3: history the gardener sees (stage changes, discoveries, wilting, death)

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. Separate tables** | `stage_transition`, `trait_discovery`, later more | Typed per kind | A new table for every kind of notable moment |
| **B. One append-only `plant_event` log (recommended)** | `kind` code plus a small JSON `detail`, written by catch-up at the world time the event happened | One table for history (Spec §7), discoveries (ADR 0004) and, later, the source for notices. New kinds need no migration | Detail is untyped in SQL; the core owns its shape |

Rule (path independence, ADR 0001): `plant_event` rows are written only when a catch-up is **saved**, at grid-aligned world times, so visiting more often never adds or moves them. A read-only advance writes nothing.

## Decision 4: enforcing append-only logs

| Option | For | Against |
| --- | --- | --- |
| A. Convention only | Nothing to maintain | One stray `UPDATE` breaks replay silently |
| **B. Trigger that rejects UPDATE and DELETE (recommended)** | Enforced in the database whatever the data-access code does; a few lines | An admin fix needs the trigger disabled deliberately (which is the point) |
| C. `DENY UPDATE, DELETE` to the app's database role | Standard SQL Server security | Depends on login and role setup, which isn't decided (A8); the owner login bypasses it |

## Decision 5: naming convention (`AGENTS.md` asks for an ADR)

| Option | For | Against |
| --- | --- | --- |
| **A. `snake_case` (recommended)** | Matches every ADR so far (`state_as_of`, `next_event_at`, `care_event`). Readable in raw SQL. Maps cleanly with Dapper or EF Core naming conventions | Not the SQL Server default style |
| B. `PascalCase` | Matches C# with zero mapping config; common in SQL Server shops | ADRs and docs would need rewording; mixed styles creep in |

Tables singular (`plant`, `care_event`), schema `dbo`.

## Smaller choices (recommendations, not contested)

- **Ids:** `bigint identity` internally. `plant` also gets a `public_id uniqueidentifier` for URLs and, from Phase 4, cross-shard visits, so internal ids never leak.
- **Times:** `datetimeoffset(3)`, always written as UTC. Maps directly to .NET `DateTimeOffset` from `TimeProvider`. World time and server receipt time are separate columns where both matter.
- **Hash:** SHA-256 of the canonical genome string (format version included), `binary(32)`.
- **JSON:** native `json` type (Colin confirmed SQL Server 2025 on 2026-12-09). It validates on write and stores a binary form, so no `ISJSON` check is needed.
- **Care event times:** `occurred_at` is the world time the server received the action, never a time the client claims, so care can't be back-dated behind a checkpoint. Catch-up applies it inside the step walk.
- **Idempotency:** `care_event.client_request_id` (unique per plant) so a retried "water" button doesn't water twice.
- **Gardener:** a minimal `gardener` row (id, display name, created) so a plant has an owner and notices have a recipient later. No auth columns until auth is designed.
- **Debug provenance:** each checkpoint records `rules_version` (core plus catalogue version) and `compression_factor` in effect (ADR 0002's optional note), cheap and useful when a tuning change surprises someone.

## Proposed schema (recommended options)

**`gardener`**: `gardener_id` bigint PK · `display_name` nvarchar(100) · `created_at` datetimeoffset

**`genome`** (immutable): `genome_id` bigint PK · `hash` binary(32) unique · `format_version` smallint · `sequence` nvarchar(max) (the two locus strings, canonical text) · `created_at`

**`plant`**:

| Column | Type | Note |
| --- | --- | --- |
| `plant_id` | bigint PK | |
| `public_id` | uniqueidentifier, unique | |
| `gardener_id` | FK gardener | |
| `genome_id` | FK genome | Germline genome |
| `random_seed` | bigint | ADR 0001: random source = seed + step index |
| `planted_at` | datetimeoffset | World time |
| `stage` | varchar(32) | Code from the core; no check constraint while A6 is open |
| `is_alive` | bit | |
| `biological_age_s` | float | Accumulated biological seconds (ADR 0002) |
| `state_as_of` | datetimeoffset | Grid-aligned checkpoint |
| `state_format_version` | smallint | |
| `state` | json | Health, hydration, nutrients, etc. (owned by the core) |
| `next_event_at` | datetimeoffset null | Filtered index where not null and alive |
| `next_event_kind` | varchar(32) null | |
| `has_sport` | bit | Quick flag; details in `plant_sport` |
| `rules_version` | varchar(32) | |
| `compression_factor` | float | |
| `row_version` | rowversion | Optimistic concurrency on save |
| `created_at` | datetimeoffset | |

**`plant_sport`** (somatic branch mutation, append-only): `plant_sport_id` PK · `plant_id` FK · `branch_key` varchar(32) (which branch; meaning set by rendering, G5) · `genome_id` FK (the branch's genome) · `arose_at` world time

**`care_event`** (append-only, trigger-enforced): `care_event_id` bigint PK · `plant_id` FK · `action` varchar(32) (code; no check constraint while G4 is open) · `parameters` json null · `occurred_at` world time · `recorded_at` server time · `client_request_id` uniqueidentifier null, unique per plant · index (`plant_id`, `occurred_at`, `care_event_id`)

**`plant_event`** (append-only, trigger-enforced): `plant_event_id` bigint PK · `plant_id` FK · `kind` varchar(32) (`stage_changed`, `trait_discovered`, `sport_arose`, `wilted`, `recovered`, `died`, ...) · `detail` json null · `occurred_at` world time · index (`plant_id`, `occurred_at`)

## One-person test

Pass. Six small tables, two triggers, no jobs, no extra services. The hybrid state keeps tuning out of migrations.

## Decision

**Accepted by Colin, 2026-12-09:** 1C hybrid state, 2B genome table, 3B one `plant_event` log, 4B triggers, 5A `snake_case`, and the smaller choices above, on SQL Server 2025 with native `json` columns.

Added while writing the migration, in the same spirit: the `genome` and `plant_sport` tables get the same reject-UPDATE-and-DELETE trigger as the logs, and every `datetimeoffset` column has a check constraint that its offset is +00:00, so "always UTC" is enforced rather than assumed.

## Consequences (once accepted)

- `db/migrations/0001_initial.sql` written from the schema above, forward-only (done 2026-12-09).
- `SPEC.md` §3.1 and §8 filled in from this ADR.
- `AGENTS.md`: SQL naming row settled.
- `KNOWN-GAPS.md`: SQL Server 2025 recorded against A1; migration runner (plain scripts, DbUp or EF Core) stays open in `DEPLOYMENT.md`.
- When notices are specified, a `notice` outbox table is added by a later migration, fed from `plant_event`.
