# 0015. Plant state document, format version 1

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin) · Amended by ADR 0017 (2026-12-19): `development.life_rules_version` added to format v1 in place (no rows existed), migration 0009

Writes down version 1 of the core-owned `plant.state` json document (ADR 0005, Decision 1C) and decides whether and how the database checks its shape. Builds on ADR 0001 (lazy catch-up, path independence, grid-aligned checkpoints), ADR 0005 (hybrid typed columns plus a versioned `state` document, `state_format_version`, upgrade on load), ADR 0007 (sports, `CARN`), ADR 0008 (needs, stress, condition, pruning), ADR 0009 (resurrection, rebloom, discoveries) and ADR 0010 (cycle, flush, development offset, dormancy). No code or migration is written until this ADR is accepted.

## Context

Settled and not reopened:

- **Hybrid state (ADR 0005, 1C):** a value gets a typed column only when something outside the core needs it. Everything else lives in the `state` json document, which the core reads and writes. `state_format_version` (smallint, column) lets the core upgrade old documents on load. Tuning changes need no migration.
- **Typed columns already hold:** `stage`, `is_alive`, `biological_age_s`, `state_as_of`, `next_event_at`/`next_event_kind`, `has_sport`, `rules_version`, `compression_factor`. The document never repeats them.
- **Path independence (ADR 0001):** `Advance(Advance(s, t0, t1), t1, t2)` must equal `Advance(s, t0, t2)`. A plant saved and reloaded at t1 must continue exactly as one that was never saved.
- **One fact, one place (ADR 0010, 5B):** death is `is_alive = 0`, not a stage or a condition.
- **Fields already agreed:**

| Source | Fields |
| --- | --- |
| ADR 0008 | `hydration`, `nutrients`, `stress`, `condition` (band), `condition_average`, `spent_flowers`, `damaged_growth` |
| ADR 0010 Decision 6 | `cycle`, `flush`, `development_offset_s`, `dormancy` (`null` or `{ reason, since }`, reasons `drought`, later `winter`) |

Writing these out as one format showed four things the catch-up needs that no ADR lists, and two meanings left loose. They are proposed below (Decision 1) rather than settled quietly in code.

| # | Gap | Why catch-up needs it |
| --- | --- | --- |
| 1 | **Lasting size loss** | ADR 0008: a dying plant recovers "with lasting loss of size", and pruning healthy growth gives "smaller realised size". `condition_average` alone can't carry a one-off cut |
| 2 | **Deadheading offset kept apart from rebloom** | ADR 0010 caps deadheading at +30% of the flowering share. With one `development_offset_s` the core can't tell how much of the cap is used once rebloom has added its flush |
| 3 | **Removed sport branches** | ADR 0008 lets a gardener prune a sport branch by choice. `plant_sport` is append-only and records that the branch arose, not that it was cut |
| 4 | **Traits already discovered** | A `trait_discovered` event is written the first time a trait shows. Catch-up reads only the state and care events, never `plant_event`, so it must remember which traits it has already announced or it would announce them again |
| 5 | **`condition` band values** | ADR 0008 lists "healthy to dead". Dead is `is_alive = 0` (ADR 0010), so the band would say the same thing twice |
| 6 | **What `condition_average` averages** | ADR 0008 says "running average of condition"; condition is a band, so the number behind it needs naming |

## Decision 1: what version 1 holds

| Option | For | Against |
| --- | --- | --- |
| A. Only the fields ADRs 0008 and 0010 list | Nothing new to approve | Gaps 1 to 4 then have to be invented in code, or catch-up can't meet ADR 0008/0010's rules (deadhead cap, lasting size loss, one discovery notice per trait) |
| **B. Agreed fields plus the four gap fills, with the two meanings pinned (recommended)** | Every rule in the accepted ADRs has the state it needs; v1 doesn't need a v2 the moment catch-up is written | Four more fields to approve |
| C. B plus fields for later phases (seed count for Phase 3, winter data for Phase 2) | Fewer version bumps later | Adds later-phase design to Phase 1 (`AGENTS.md`: don't). A later field is a v2 with an upgrader, which is cheap |

Pinned meanings with B:

- `condition.band` is one of `healthy`, `stressed`, `wilting`, `dying`. A dead plant keeps the band it had when it died (as its stage freezes); `is_alive` says it is dead.
- `condition.average` is the mean over the plant's life of `1 - stress`, taken once per grid step (1 is perfectly kept, 0 is always at death's door). The number of steps is `(state_as_of - planted_at) / step`, so no counter is stored.

## Decision 2: layout

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Flat | Every field at the top level | Shortest paths; one C# record | Fifteen unrelated names side by side; later additions crowd one namespace |
| **B. Grouped one level deep (recommended)** | `needs`, `condition`, `development`, `pruning`, `dormancy`, `discovered_traits` | Groups match the ADRs (needs and condition: 0008; development and dormancy: 0010), so a reader finds a field by the rule that uses it. Maps to small C# records. A v2 field lands in an obvious group | One extra level in paths |
| C. Deeply nested per trait or per mechanism | Room for anything | Shape follows today's guesses about trait effects; harder to check |

## Decision 3: how numbers are written

This is the one real risk in the format. SQL Server's documentation for the `json` type warns that converting text to `json` can round numbers ("Store decimals as decimal values to keep precision", [json data type](https://learn.microsoft.com/en-us/sql/t-sql/data-types/json-data-type)). If a saved number comes back even one bit different, a plant saved at t1 drifts from one advanced straight through, which breaks path independence and the Spec §9 determinism test.

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Full doubles | `System.Text.Json` writes the shortest round-trip form of each double | No extra rule in the core | Relies on SQL Server storing and returning every double bit-exactly, which its docs don't promise |
| **B. Fixed decimals, rounded in the core at every grid step (recommended)** | Every fractional value is rounded to 6 decimal places as the last part of each step, saved or not. The document then holds short decimals (`0.482113`) that survive any reasonable round trip | Saved and unsaved paths hold exactly the same numbers, so path independence holds by construction. 6 places is far finer than any rule needs (an hourly drain step is around 0.003) | Rounding is part of the rules: changing the places is a rules change. One round-trip test against SQL Server is needed before code depends on it |
| C. Integers in fixed point | Meters stored as millionths (`482113`) | Exact everywhere with no doubt | The core does fixed-point maths or converts at the edges; less readable in SQL and in logs |

Other value rules (all options): times are world-time UTC strings with milliseconds and `Z` (`2026-12-20T14:00:00.000Z`), on the step grid, matching `datetimeoffset(3)`. Biological durations are whole seconds with an `_s` suffix, as `biological_age_s`. Codes are lower-case `snake_case` strings, like the stage and care codes.

## Decision 4: reading rules

ADR 0005 already settles that the core upgrades an older document on load and writes the current version on save. What is open is how strict the reader is.

| Option | For | Against |
| --- | --- | --- |
| **A. Strict: every v1 key required, unknown keys rejected (recommended)** | An unknown key means a newer build wrote the row; stopping is safer than silently dropping the key on the next save. Missing keys are bugs, caught at once. `null` only where the format says so (`dormancy`) | A hand-edited row with a typo fails to load (which is the point) |
| B. Lenient: missing keys default, unknown keys ignored | Tolerant of hand edits | An older build would quietly delete a newer build's fields on save; defaults hide bugs that later break replay |

Upgrades stay in the core as pure functions (v1 to v2, v2 to v3, ...), each with tests. An upgrader can be deleted once no row has that version (one query on the typed column). A bulk rewrite by migration stays possible but is not the plan.

## Decision 5: should the database check the shape?

SQL Server 2025's `json` type already rejects text that isn't a JSON object or array. Check constraints can use `JSON_PATH_EXISTS` and `JSON_VALUE` on a `json` column (Microsoft's own example is `CHECK (JSON_PATH_EXISTS(order_details, '$.basket') = 1)`). SQL Server has no JSON Schema validation function, as far as I could find.

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. No check beyond the `json` type | The core's strict reader (Decision 4) is the only guard | No migration; nothing to keep in step | An admin script or a future second writer can store an array or a half-written document, found only when catch-up next loads it |
| **B. Shape check per format version (recommended)** | One check constraint: the version is a known one **and** the required top-level paths for that version exist. Migration `0007_plant_state_check.sql` | Catches the mistakes that matter (wrong version, missing group, an array) in the database, whoever writes. Small: 15 `JSON_PATH_EXISTS` calls. Matches how ADR 0005 put UTC and append-only rules in the database. A format bump already needs an ADR, so one more migration is the right weight | Each new format version needs a migration that replaces the constraint (keeping the old version's branch while old rows remain) |
| C. B plus value ranges | Adds `stress` between 0 and 1, band in the four codes, and so on, through `JSON_VALUE` (codes inside a json document can't take a foreign key, so ADR 0011's reference tables can't apply here) | Strongest guard | Duplicates the core's rules in SQL; tuning a range (hydration's waterlogged ceiling, for example) would need a migration, which ADR 0005 set out to avoid |
| D. Stored procedure that validates on save | The app saves through `dbo.save_plant_state` | Room for any rule | Every save goes through a procedure; the rules still duplicate the core's; more to maintain than a constraint |

## Proposed format version 1 (recommended options)

```json
{
  "needs": {
    "hydration": 0.824500,
    "nutrients": 0.612000
  },
  "condition": {
    "band": "healthy",
    "stress": 0.041200,
    "average": 0.972310,
    "size_loss": 0.000000
  },
  "development": {
    "cycle": 1,
    "flush": 1,
    "deadhead_offset_s": 0,
    "rebloom_offset_s": 0,
    "life_rules_version": 1
  },
  "pruning": {
    "spent_flowers": 0.000000,
    "damaged_growth": 0.000000,
    "removed_branches": []
  },
  "dormancy": null,
  "discovered_traits": []
}
```

(`System.Text.Json` writes `0.8245`, not `0.824500`; trailing zeros are shown here only to show the 6-place rule.)

| Path | Type | Range or values | Meaning | Source |
| --- | --- | --- | --- | --- |
| `needs.hydration` | number, 6 dp | 0 or more; above 1 is waterlogged | Soil moisture; drains on world time | ADR 0008 |
| `needs.nutrients` | number, 6 dp | 0 or more; above 1 is root burn | Food; used by biological growth | ADR 0008 |
| `condition.band` | string | `healthy`, `stressed`, `wilting`, `dying` | Current band, with hysteresis; frozen at death | ADR 0008 (pinned here) |
| `condition.stress` | number, 6 dp | 0 to 1 | One stress value; 1 means death (or drought dormancy for `RES`) | ADR 0008, 0009 |
| `condition.average` | number, 6 dp | 0 to 1 | Life mean of `1 - stress` per grid step; sets realised size and flowering | ADR 0008 (pinned here) |
| `condition.size_loss` | number, 6 dp | 0 to 1 | Lasting share of `HGT` potential lost to dying or cutting healthy growth | New (gap 1) |
| `development.cycle` | integer | 1 or more | Which flowering cycle; annuals stay at 1 | ADR 0010 |
| `development.flush` | integer | 1 or 2 | Flush within the cycle; 2 only with rebloom | ADR 0010 |
| `development.deadhead_offset_s` | integer | 0 to the cap (30% of the flowering share) | Biological seconds added by deadheading | ADR 0010 (split, gap 2) |
| `development.life_rules_version` | integer | 1 or more; set at planting, never changed | Rules file version whose stage shares and milestones this plant keeps for life | ADR 0017 (added in place) |
| `development.rebloom_offset_s` | integer | 0 or more | Biological seconds added by a rebloom flush | ADR 0010 (split, gap 2) |
| `pruning.spent_flowers` | number, 6 dp | 0 to 1 | Share of current flowers that are spent and can be deadheaded | ADR 0008 |
| `pruning.damaged_growth` | number, 6 dp | 0 to 1 | Share of growth damaged by wilting that can be trimmed | ADR 0008 |
| `pruning.removed_branches` | array of strings | `branch_key` values from `plant_sport` | Sport branches the gardener chose to cut | New (gap 3) |
| `dormancy` | object or `null` | `{ "reason": "drought", "since": "<UTC time>" }` | Dormant, and why; development paused | ADR 0010 |
| `discovered_traits` | array of strings | catalogue trait codes, in discovery order, no repeats | Traits already announced by `trait_discovered` | New (gap 4) |

`ADR 0010`'s `development_offset_s` is the sum `deadhead_offset_s + rebloom_offset_s`, worked out by the core when it needs it, not stored.

### Migration `0007_plant_state_check.sql`

```sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Known format versions and their required paths (ADR 0015). A new version replaces this constraint,
-- keeping each older branch while rows of that version remain.
ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT ck_plant_state_shape
    CHECK (
        state_format_version = 1
        AND JSON_PATH_EXISTS(state, '$.needs.hydration') = 1
        AND JSON_PATH_EXISTS(state, '$.needs.nutrients') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.band') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.stress') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.average') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.size_loss') = 1
        AND JSON_PATH_EXISTS(state, '$.development.cycle') = 1
        AND JSON_PATH_EXISTS(state, '$.development.flush') = 1
        AND JSON_PATH_EXISTS(state, '$.development.deadhead_offset_s') = 1
        AND JSON_PATH_EXISTS(state, '$.development.rebloom_offset_s') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.spent_flowers') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.damaged_growth') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.removed_branches') = 1
        AND JSON_PATH_EXISTS(state, '$.dormancy') = 1
        AND JSON_PATH_EXISTS(state, '$.discovered_traits') = 1
    );
GO

COMMIT TRANSACTION;
GO
```

`ck_plant_state_format_version` (`> 0`, migration 0001) stays; the new check is stricter. `dbo.plant` has no rows yet, so `WITH CHECK` has nothing to reject.

### Checks to run on a scratch database before the real one

1. `JSON_PATH_EXISTS` returns 1 for a key whose value is `null` (`$.dormancy`). If it doesn't, that path is checked with `JSON_QUERY`/`OPENJSON` instead.
2. Round trip: insert documents holding 6-place values (including `0.000001`, `0.999999`, `1.5`, `0.1`, `0.3`) and read them back with `CAST(state AS nvarchar(max))`; every number must come back as the same text, or parse to the same double. This settles Decision 3 against the real server.
3. Rejections: an array, a document missing `condition`, and version 2 are each refused by `ck_plant_state_shape`.

## Decision 6: who reads the document

| Option | For | Against |
| --- | --- | --- |
| A. The API passes the raw document to the front end | No mapping code | The front end then depends on the stored format; every v2 breaks the client. `discovered_traits` and offsets are internal bookkeeping |
| **B. Core-internal; the API returns a view model built from it (recommended)** | The format can change behind a stable API. Matches the plant core rule: only the core owns the document | One mapping per screen (Spec §7 needs only a handful of values) |

## One-person test

| Option set | Result |
| --- | --- |
| Recommended (1B, 2B, 3B, 4A, 5B, 6B) | Pass. One documented shape, one rounding rule, one constraint, no new tables or jobs |
| 3C | Pass, but fixed-point maths across the core is more code to get right |
| 5C or 5D | Pass, but every tuning change risks a migration, against ADR 0005's reason for the document |

## Data and schema consequences

- No column changes. `plant.state` and `plant.state_format_version` exist (migration 0001).
- One check constraint by migration 0007 if 5B is accepted.

## Rollout (after approval)

1. Write `db/migrations/0007_plant_state_check.sql`.
2. On Colin's PC: back up, dry run, run the three scratch checks above on a scratch database, then apply to the real database (printing and confirming the target database before every runner call).
3. Spec §3.1 and §8 point to this format; commit and push.

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2B, 3B, 4A, 5B, 6B**, with format version 1 and migration 0007 as above.

## Consequences

- `SPEC.md` §8 gains the format v1 table; §3.1 points to it. Minor version bump.
- ADR 0008 and ADR 0010 field lists are read through this format: `development_offset_s` is stored as its two parts; `condition` has no `dead` value.
- The plant core's state record, reader and (later) upgraders follow this ADR. The determinism tests in Spec §9 include a save-and-reload-midway case.
- A format change from now on is an ADR, a version bump, an upgrader in the core and a migration replacing `ck_plant_state_shape`.
