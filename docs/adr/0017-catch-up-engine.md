# 0017. The catch-up engine: how a plant is aged

Date: 2026-12-19 · Status: **Accepted** 2026-12-19 (Colin)

Answers Colin's request of 2026-12-19: work out what is involved in the lazy catch-up engine that ages a plant. ADR 0001 chose the model (checkpointed lazy catch-up on a fixed world-time grid, path independent, with a predicted next event for notices). This ADR lists what the engine has to do, what it depends on, and the decisions ADR 0001 left open. No code is written until this ADR is accepted and the spec sections it depends on are approved.

## Context

Settled and not reopened:

| Source | What it fixes for the engine |
| --- | --- |
| ADR 0001 | `Advance(state, from, to, careEvents, environment)` is a pure function. It walks a fixed step grid anchored to absolute world time. Checkpoints are saved only on grid boundaries. Care is applied at its recorded world time, in order, inside the walk. Randomness comes from plant seed plus step index, never from call order. `Advance(Advance(s, t0, t1), t1, t2) = Advance(s, t0, t2)`. Each advance predicts `next_event_at`; a small in-process job advances plants whose event is due |
| ADR 0002 | Biological rate = global factor (config, ~9) × expressed `PACE`, only while the environment permits growth. Accumulated biological age is stored, so a factor change affects only future growth |
| ADR 0007, 0009 | Expressed genes the engine reads: `MAT`, `LONG`, `PACE`, `GF`, `VIG`, `DRT`, `NUT`, `TRI`, `CARN`, `LUM` (vigour cost), `RES`, `RBL1`/`RBL2`. Sports change appearance and novel-trait loci only. Somatic sport 1 in 20 lives; 1 in 50 sports activates a latent trait. Triggers control expression, never activation |
| ADR 0008 | Water, feed, prune. Hydration drains on world time (base rate from the port's evaporation, slowed by `DRT` and `TRI`); nutrients are used by biological growth (`NUT`). One `stress` value with hysteresis bands. No-care targets: stressed ~2.5 days, wilting ~4, dead ~7. Over-care penalties, no cooldowns. Condition over life sets realised size and flowering |
| ADR 0010 | Stage is a pure function of biological age, from shares of `MAT` and `LONG` plus deadhead and rebloom offsets. Wilting, dying and dormancy pause development. Transitions land on the grid step where age crosses the boundary. Death freezes the stage |
| ADR 0015 | State format v1. Every fractional value is rounded to 6 places at the end of every grid step, saved or not. Strict reader |
| ADR 0016 | Events become `plant_event` rows; notices are written in the same transaction as the catch-up. Predicted kinds include `needs_water` and `needs_food`, deduplicated by `needs_water:<plant>:<due time>` |

## What the engine involves

### Inside the plant core (pure, no database, no clock)

| # | Piece | What it does | Depends on |
| --- | --- | --- | --- |
| 1 | Catalogue reader | Reads `catalogue/gene-catalogue.vNNNN.json` (the core reads the file, never the tables, ADR 0012) | Catalogue v1 (exists) |
| 2 | Genome parser | Parses canonical text (`VA1 C1` header, two strands, ADR 0014) and checks the hash | ADR 0003, 0014 |
| 3 | Expression | Works out the phenotype: dominance for discrete loci, mean for continuous, clamping, latent loci, compound traits (`CARN`), sport branches | ADR 0007, 0009 |
| 4 | State v1 reader and writer | Strict json, 6-place rounding | ADR 0015 |
| 5 | Random source | Deterministic draws keyed by plant seed and step (Decision 5) | |
| 6 | **Step function** | Advances one grid step: environment sample, gate, drains, growth, stress and bands, stage, dormancy, discoveries, rounding (proposed order below) | 1 to 5, port, rates (gap below) |
| 7 | Care application | Applies water, feed and prune to the state at the care event's time | 4, 6 |
| 8 | Walk (`Advance`) | Loops steps from the checkpoint to the target time, applying care events in order, collecting events | 6, 7 |
| 9 | Prediction | Finds the next notable moment if nothing changes (Decision 6) | 8 |
| 10 | Result | New state, typed column values (`stage`, `is_alive`, `biological_age_s`, `state_as_of`, `next_event_*`, `has_sport`), new `plant_event` rows, any new sport genome | 8, 9 |

### Outside the core

| # | Piece | What it does |
| --- | --- | --- |
| 11 | Fixed environment adapter | Phase 1's `IEnvironment`: day and night on a fixed schedule, constant evaporation and soil nutrients, always in season, moon phase |
| 12 | Persistence adapter | Load plant, genome(s) and care events after `state_as_of`; lock (Decision 7); save checkpoint, insert events, sport genome (`genome` by hash) and `plant_sport`, notices and deliveries, all in one transaction |
| 13 | Callers | API read (advance and save, then project to now for display), care command, visitor read (advance, never save; Phase 4), notice job (ADR 0016) |
| 14 | Life simulator (dev tool) | A small console project that runs a founder through a scripted care pattern and prints each step as CSV. Used to tune rates and to check the targets in ADR 0008 and 0010. No new dependency |

### Proposed order of work inside one step

Written down so it can be approved once; the order changes results, so it is part of the rules.

1. Sample the environment at the step's start time.
2. Apply care events that fall in this step (Decision 2).
3. Hydration drains by the step's world time (evaporation × `DRT`/`TRI` modifiers).
4. Development: if growth is permitted, the plant is not wilting or dying, and not dormant, biological age grows by step × factor × `PACE`.
5. Nutrients are used in proportion to the biological seconds just grown (`NUT`); `CARN` tops up if low and the port reports poor soil (wording clarified by ADR 0019, 2026-12-22).
6. Stress rises if any need is unmet (dry, hungry, waterlogged, root burn), falls if all are met (`VIG`, `LUM` cost); band moves with hysteresis.
7. Death (stress reaches 1) or drought dormancy instead, for an expressed `RES` plant whose only unmet need is water; revival when watered.
8. Stage from biological age plus offsets; flowering accrues `spent_flowers`, wilting accrues `damaged_growth`; rebloom flush check at the end of flowering; death from old age at the end of senescence.
9. Sport draw (Decision 5) and trait discovery (first time an expressed trait's trigger is met).
10. `condition.average` takes this step's `1 - stress`.
11. Round every fractional value to 6 places.

## Decision 1: step size

ADR 0001 left the step as a core constant to set in the spec. Hydration drains around 0.01 to 0.04 an hour on the no-care targets, the founder annual lives about 27 days, and full neglect kills it in about 7.

| Option | Steps in an annual's life | For | Against |
| --- | --- | --- | --- |
| A. 1 minute | ~39,000 | Event times to the minute | 60× the work of B for no visible gain; prediction walks become long |
| B. 15 minutes | ~2,600 | Smoother event times ("wilted at 14:15") | 4× the work of C; still nothing in the rules changes faster than hourly |
| **C. 1 hour (recommended)** | ~650 | ADR 0001's example. Changes per step stay small (a few hundredths at most). Day and night boundaries fall on hours. A year of absence is ~8,800 steps, still cheap. Notices "around 3 pm" are precise enough for a plant | Events are stamped to the hour; the display covers the gap (Decision 3) |

The grid is anchored to UTC hour boundaries (a step starts at `hh:00:00.000Z`). Changing the step later is a rules change: it changes results.

## Decision 2: care that falls inside a step

A gardener waters at 14:23; the grid has steps at 14:00 and 15:00.

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. Apply at the start of the step it falls in (recommended)** | Water at 14:23 acts as if at 14:00 | One step size everywhere; every event lands on the grid. Path independent, since the step a care event falls in depends only on its time. The checkpoint is never later than the start of the current step, so the event is never in the past of a saved checkpoint (given Decision 7) | Up to an hour of drying is skipped for that care. Negligible against a 2.5-day drying time |
| B. Split the step at the care time | 14:00 to 14:23, then care, then 14:23 to 15:00 | Exact timing | Steps of varying length; rounding still happens only at grid ends, so sub-steps need their own rule. More code for no visible gain |
| C. Apply at the end of its step | Water at 14:23 acts at 15:00 | Simple | The plant keeps drying after the gardener watered; a plant at the edge of death could die after being watered |

## Decision 3: what the gardener sees between grid points

Checkpoints are saved only on grid boundaries, so the saved state can be up to an hour old.

| Option | For | Against |
| --- | --- | --- |
| A. Show the last checkpoint | Nothing extra to build | Water at 14:23 and the meter doesn't move until 15:00. Confusing on exactly the action that matters most |
| **B. Advance and save to the last boundary, then project the part step to now without saving (recommended)** | The meter moves at once. Same step function with a shorter time; nothing is saved, so path independence is untouched. Visitors already need a read-only advance | The view's numbers are a projection; they are not rounded and not stored (fine, as the API returns a view model, ADR 0015 6B) |

## Decision 4: when a plant's life starts on the grid

`planted_at` is the moment of planting, not a grid boundary. ADR 0015 counts `condition.average`'s steps as `(state_as_of - planted_at) / step`, which only works if `planted_at` is on the grid, and the first checkpoint must be on the grid and not before `planted_at` (`ck_plant_state_after_planting`).

| Option | For | Against |
| --- | --- | --- |
| **A. Life starts at the next boundary: `planted_at` = planting time rounded up to the hour (recommended)** | Every step is whole; ADR 0015's step count works. The seed simply sits for up to an hour before its first step. `created_at` keeps the real moment | The stored planting time is up to an hour later than the tap |
| B. A short first step from planting to the next boundary | Exact | The one partial step in the whole design; ADR 0015's count has to change to a ceiling |

## Decision 5: randomness

Phase 1 needs random draws only for somatic sports (whether, when, which branch, which locus, which allele, whether it activates a latent trait). Germline mutation is Phase 3.

### 5a. Random source

| Option | For | Against |
| --- | --- | --- |
| A. `System.Random(seed + step)` | Built in | .NET doesn't promise the seeded sequence stays the same across versions; a runtime upgrade could change a plant's life. Adding a second draw in a step shifts every later draw |
| **B. Counter-based hash, keyed by plant seed, step index and a named purpose (recommended)** | Each draw is a pure function of `(seed, step, "sport.locus")`, written in the core (SplitMix64 or similar, a few lines, no dependency). Stable across runtimes. A new kind of draw never shifts existing ones | Our own code to test (golden values in tests) |

### 5b. When a sport happens

| Option | For | Against |
| --- | --- | --- |
| A. A small chance every step | Matches "can happen any time" | The per-step chance has to be derived from the expected life length, which care changes; harder to reason about |
| **B. Drawn once at planting: whether (1 in 20), and the biological age it appears at, between the end of `seedling` and the end of `flowering` (recommended)** | One draw, easy to test and to tune. Care can't raise or lower the odds, matching ADR 0008 8A, except that a plant that dies first never shows its sport. The core knows the sport's age in advance, so `next_event_at` could include it (left out: a sport should be a surprise) | A neglected plant that dies young misses its sport; accepted as natural |

## Decision 6: predicting the next event

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Formulas per event kind | Solve "when does hydration reach the need line", "when does age reach the next stage boundary", and so on | Fast | Must allow for gating (night pauses growth, not drying), pauses while wilting, `CARN`, dormancy. Every rule exists twice and the two will drift |
| **B. Simulate forward with no further care, up to a horizon (recommended)** | Run the same walk, read-only, from the new checkpoint until the first notable event: `needs_water`, `needs_food`, a band change, a stage change, death. Horizon 14 days; nothing found means `next_event_at` is null | Exactly matches what will happen, by construction. No second copy of the rules. ~336 steps per save at most | A little more work per save. Cheap at hourly steps |

## Decision 7: two requests at once

The race: a catch-up loads care events at 15:00:01 and saves a checkpoint at 15:00. Meanwhile a water command stamped 14:59:59 commits. Its step (14:00) is before the new checkpoint, so no later catch-up reads it: the water is lost. `row_version` alone doesn't stop this, because the care insert doesn't touch the plant row.

| Option | For | Against |
| --- | --- | --- |
| A. Optimistic only (`row_version`, retry on conflict) | No locking | Misses the race above. Fixing it means the care command also bumps the plant row, which is a lock by another name |
| **B. Every write path takes an update lock on the plant row first, then stamps world time (recommended)** | Care, catch-up save and the notice job are serialised per plant. The care command stamps `occurred_at` inside the lock, so it can never fall before a saved checkpoint. One plant's writes are rare and short | A slow catch-up briefly blocks a care tap on the same plant (milliseconds at hourly steps) |

Read-only paths (visitors, projection) take no lock. `row_version` stays as a guard.

## Decision 8: where the care and stress rates live

ADR 0008 set targets (stressed at ~2.5 days, and so on), not rates. The engine needs numbers: drain per hour, the need lines, stress rise and fall rates, hysteresis margin, waterlogging and root burn penalties, feed amount, how fast spent flowers and damaged growth build up, what deadheading and trimming do, the rebloom "well kept" line, the `LUM` vigour cost.

| Option | For | Against |
| --- | --- | --- |
| A. Constants in code | Simplest | Tuning is a code change; nothing records which values a plant was advanced with |
| **B. A versioned rules file read by the core, `rules/core-rules.vNNNN.json`; its version goes into `plant.rules_version` with the catalogue version (recommended)** | Matches how the catalogue works. Tuning is a new file version; the checkpoint records which rules produced it. Changes apply from each plant's next catch-up, like a factor change (ADR 0002) | One more file format; the core must refuse a plant saved under a rules version it doesn't have (or carry on under the new one; see small rules) |
| C. In the gene catalogue's `tuning` block | One file | Catalogue versions are loaded into immutable tables and referenced by genomes; a care-rate tweak would need a new catalogue version and a database load |

### Stage shares move to the rules file too (with B; Colin agreed 2026-12-19)

The rules file also holds the stage shares per growth form and the milestones (Decision 9). Stage lengths have two parts: `MAT` and `LONG` are genes and stay in the genome (ADR 0002 unchanged); only the shares move.

| Accepted ADR | Effect |
| --- | --- |
| 0002 | None: durations stay genetic and in biological time |
| 0003 | None: shares are tuning, not gene meaning |
| 0010 | Amended in one line: stage shares per growth form live in the rules file, not the catalogue |
| 0012, 0013 | None: shares were never loaded into catalogue tables. Catalogue v1's `growth_forms.stage_shares` stays in the file (it can't be edited) and the core ignores it; a later catalogue version drops it |
| 0014 | None: genome text holds no shares, so `annual-01`'s hash is unchanged |

Why: a genome is tied to its catalogue version, so shares retuned in catalogue v2 would never reach plants grown from `annual-01` without a new founder genome. In the rules file a retune reaches every new plant.

**Life-pinned values.** A plant moved onto new shares mid-life can jump stages (seedling share cut from 19% to 12%: a seedling becomes vegetative at its next visit). So each plant keeps the **stage shares and milestones of the rules version it was planted with**, for its whole life; rates and other rules still follow S2. Annuals live about 4 weeks, so new values reach every plant quickly; long-lived trees are revisited in Phase 3. This needs one stored value, the planting rules version (`development.life_rules_version` in the state document is the natural place). **Colin decided 2026-12-19: an in-place change to format v1**, not a format version 2, since no plant rows exist yet (so no upgrader is needed). `development.life_rules_version` (integer, the `NNNN` of `rules/core-rules.vNNNN.json`, set at planting, never changed) joins v1, and migration 0009 below adds its path to `ck_plant_state_shape`. Amends ADR 0015.

The actual formulas and starting values are their own piece of work (a rates ADR, raised as G11), tuned with the life simulator against ADR 0008's targets. One reading needs pinning first: "stress starts at ~2.5 days" can mean stress first rises then (so it climbs 0 to 0.5 in 1.5 days, then 0.5 to 1 in 3 days, and must slow once wilting), or that the stressed band (0.25) is reached then (so one steady rate of ~0.17 a day fits all three targets, with the need line crossed at about day 1).

## Decision 9: engagement through the life

Raised by Colin 2026-12-19: would hourly steps make progress feel slow, and should progress be fast early and slower later, as many games do?

The step size doesn't set the felt pace. Growth per real day comes from the global factor × `PACE` (ADR 0002), whatever the step, and the display projects to the moment the gardener looks (Decision 3). What decides engagement is how often something visible happens. In the founder annual the gap is the middle: seed ~1 day, seedling ~3, then ~13 days of `vegetative` with no event before first flower.

| Option | How | For | Against | Changes ADR 0001/0002? |
| --- | --- | --- | --- | --- |
| A. As now | Stage shares from ADR 0010 | Nothing to do | The 13-day quiet stretch, where a beginner is most likely to drift away | No |
| **B. Retune early shares and add growth milestones (recommended)** | Shorter `seed` and `seedling`; small visible milestones inside long stages | Something new every day or two without changing the life's length. Milestones are a pure function of biological age, so they are path independent and predictable like stage changes | A few more events to design and draw (fits G5) | No |
| C. Rate curve on age | Biological rate high when young, slowing with age | The classic game curve | A third rate knob beside factor and pace; amends ADR 0002. Over a 4-week life it moves the quiet stretch rather than filling it | Yes, 0002 |
| D. Curve across the gardener's journey (later) | Annuals first (weeks), then shrubs (months), then trees (a year or more) | The log curve applied to the gardener's commitment, using growth forms and `PACE` that already exist | Needs several plants (Phase 3, Colin 2026-12-19) | No |

### Proposed starting values with B (tuning, founder annual, ~4.5 biological days per real day)

| Stage | Share now | Proposed share | Real time | Milestones inside the stage (share of the stage's span) |
| --- | --- | --- | --- | --- |
| `seed` | 6% of `MAT` | 3% | ~0.5 day | none (germination is the stage change) |
| `seedling` | 19% | 12% | ~2 days | first true leaves (50%) |
| `vegetative` | 75% | 85% | ~14.5 days | second leaf pair (15%), side shoots (35%), half height (55%), full leaf (75%), buds forming (90%) |
| `flowering` | 60% of `LONG` | unchanged | ~6 days | first flower is the stage change; full bloom (30%) |

So a gardener visiting every one or two days sees a new milestone almost every visit through the first three weeks. Heights are shares of the plant's realised height, so a well-kept plant is visibly taller at each one.

What B needs:

- A `plant_event` kind `milestone` with the milestone code in `detail` (kinds are open codes, ADR 0011), included in the prediction (Decision 6) so `next_event_at` can carry it.
- Milestone codes and their shares in the rules file, with the stage shares (8B), so retuning needs no catalogue version 2. A plant keeps the shares and milestones it was planted with.
- A notice kind `milestone` (category `growth`, level `info`) if gardeners should be told: one row in the `notice_kind` lookup by a small migration. Optional; the in-app history shows milestones either way.

## Small rules to confirm

| # | Rule | Recommended |
| --- | --- | --- |
| S1 | Biological age precision | Whole seconds, rounded every step, like the other `_s` values (ADR 0015) |
| S2 | A factor or rules change while a plant is unvisited | Applies from that plant's next catch-up, from its checkpoint onwards, except stage shares and milestones, which stay as they were at planting (8B). A plant visited just before the change and one visited just after can differ slightly; accepted, since changes are rare and deliberate |
| S3 | A long absence | No cap in Phase 1. A dead plant returns at once (nothing changes after death). A dormant plant still walks (hydration still drains) |
| S4 | Care on a dead plant | Refused by the API; no `care_event` written |
| S5 | The fixed test environment's day | Daylight 06:00 to 18:00 UTC; constant evaporation and soil nutrients; always in season; moon phase from the date (needed by full-moon bloom). Set in the port contract (Spec §5) |
| S6 | Event times | A `plant_event.occurred_at` is the start of the step in which it happened |

## Gaps this raises

| # | Gap | Why |
| --- | --- | --- |
| G11 | Care and stress rates: formulas and starting values (Decision 8) | ADR 0008 gives targets only; the step function can't be written without numbers |
| G12 | Touch-closing leaves are triggered by a tap, which is read-only (ADR 0009). A read-only tap can't write a `trait_discovered` event, so when is that trait discovered? | Options: on the tap as a small write that isn't a care event; or announced when the sport arises |
| A5 (open) | Environment port contract, Spec §5 | The step function samples the port. It needs at least: growth permitted, evaporation, soil nutrients, night, moon phase, in season |

## What has to happen before code

`AGENTS.md`: no production code for a feature until its spec section is approved. Nothing in `SPEC.md` is marked Approved yet. For the engine that means:

1. Accept this ADR (Decisions 1 to 9 and S1 to S6).
2. Environment port contract, Spec §5 (A5). Could be the next ADR.
3. Rates ADR (G11), with the simulator used to check the targets. The simulator itself is a dev tool, not production code, so it could be built alongside the rates ADR if Colin agrees.
4. Mark Spec §3, §4, §5 and §8 Approved, and write §9's determinism tests concretely.

## Build order (after approval)

| Step | Delivers | Tests |
| --- | --- | --- |
| 1 | Solution scaffold (Plan milestone 1.6): `Plant.Core`, `Plant.Core.Tests`, `Environment.Fixed` | Builds with warnings as errors |
| 2 | Catalogue reader, genome parser, expression | Founder `annual-01` hash matches the database; expressed values match ADR 0014 |
| 3 | State v1 reader and writer, random source | Strict reader rejects unknown and missing keys; golden random values |
| 4 | Step function, care, walk | No-care founder hits ADR 0008's targets; well-kept founder lives ~27 days (ADR 0010) |
| 5 | Prediction | Predicted event equals the event the walk produces |
| 6 | Path independence | Property test: random care schedules, random split points (including save and reload through the v1 writer) give identical results |
| 7 | Persistence adapter and lock (milestone 1.9) | Save and reload through SQL Server gives the same result as one walk; the care race in Decision 7 can't lose an event |

## One-person test

Pass. Everything is in-process: one pure function, one small adapter, one lock per write, one dev console tool. No scheduler beyond ADR 0016's existing job, no new service, no new dependency.

## Data and schema consequences

Every column and table the engine needs exists (migrations 0001 to 0008). `rules_version` holds the rules file version with the catalogue version if 8B is accepted. One change: `development.life_rules_version` joins state format v1 in place (8B, Colin 2026-12-19), checked by migration 0009.

### Migration `0009_life_rules_version.sql`

```sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Format v1 amended in place (ADR 0017 8B): development.life_rules_version is required.
-- Safe only while dbo.plant has no rows; the script refuses otherwise.
IF EXISTS (SELECT 1 FROM dbo.plant)
    THROW 51040, 'dbo.plant has rows: amend state format v1 only while it is empty (ADR 0017).', 1;
GO

ALTER TABLE dbo.plant DROP CONSTRAINT ck_plant_state_shape;
GO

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
        AND JSON_PATH_EXISTS(state, '$.development.life_rules_version') = 1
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

Scratch checks before the real database: a v1 document without `life_rules_version` is rejected (547); one with it is accepted; the script throws 51040 when `dbo.plant` has a row; dry run shows only 0009 pending.

## Decision

**Accepted by Colin, 2026-12-19: 1C, 2A, 3B, 4A, 5a B, 5b B, 6B, 7B, 8B (stage shares and milestones in the rules file, life-pinned; state format v1 amended in place), 9B** (9D noted for Phase 3), and S1 to S6 as listed. Amends ADR 0010 (where stage shares live) and ADR 0015 (`development.life_rules_version`).

## Consequences

- `SPEC.md` §2.2 gains the step size, the care-in-step rule and the life-start rule; §8 gains the locking rule and the projection for display; §9 gains the path-independence property test and the prediction test. Minor version bump.
- ADR 0010 amended: stage shares per growth form live in the rules file.
- ADR 0015 amended: format v1 gains `development.life_rules_version` in place; `SPEC.md` §8 table gains the row; migration 0009 replaces `ck_plant_state_shape`.
- `ARCHITECTURE.md`: the random source is a keyed hash, not `System.Random`; the life simulator joins the solution layout.
- `KNOWN-GAPS.md`: G11 and G12 open until their decisions.
