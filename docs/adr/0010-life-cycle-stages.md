# 0010. Life cycle stages, transitions, dormancy and death

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin)

Answers `KNOWN-GAPS.md` A6 and fills `SPEC.md` §3.3 once accepted. Builds on ADR 0001 (lazy catch-up, path independence, `next_event_at`), ADR 0002 (global factor, pace gene, lifespan targets per growth form), ADR 0005 (`plant.stage`, `is_alive`, `state` json, `plant_event`), ADR 0007 (`MAT`, `LONG`), ADR 0008 (condition bands, wilting pauses development) and ADR 0009 (rebloom, pods, resurrection). No code is written until this ADR is accepted; the migration in Decision 7 is written once accepted.

## Context

Settled and not reopened:

- **Timing genes (ADR 0007, 5C):** `MAT` is biological days from sowing to first flower; `LONG` is biological days from first flower to death. Stage durations are shares of those two spans, set per growth form in the catalogue, so the stage list can change without touching genomes.
- **Compression (ADR 0002):** one global factor (~9) times the pace gene. Targets: annual lives ~4 real weeks; shrub first flowers in 2 to 3 months; tree first flowers in 6 to 12 months, then lives on for years. Phase 1's plant is an annual with pace 1.
- **Condition (ADR 0008):** healthy, stressed, wilting, dying, dead, driven by one `stress` value. Wilting and dying pause development. Death is final.
- **Exceptions and triggers (ADR 0009):** rebloom (`RBL1`/`RBL2`) gives a second flush after the first flowering if `condition_average` is good; pods (`PODA`/`PODD`) show in the seeding stage; a resurrection plant (`RES`) goes dormant instead of dying when dryness alone would kill it.
- **Schema (ADR 0005):** `plant.stage varchar(32)` with no check constraint "while A6 is open"; `is_alive bit`; a filtered index on `next_event_at` for living plants. A value gets a typed column only when something outside the core needs it.

The current assumption in `SPEC.md` §3.3 is Seed → Germination → Seedling → Vegetative → Flowering → Seeding → Senescence → Death, with a Wilting state reachable from any living stage. ADR 0008 already turned Wilting into a condition band, so part of the assumption has moved.

The data-layer question underneath: **which facts about a plant's life are one axis (stage), and which are separate axes (alive, condition, dormant)?** Mixing them into one code makes the stage column carry four meanings and forces the core to remember "what stage was it before it wilted or went dormant".

## Decision 1: the stage list

| Option | Stages | For | Against |
| --- | --- | --- | --- |
| A. Handoff list | 8: seed, germination, seedling, vegetative, flowering, seeding, senescence, death, plus a wilting state | Familiar; already in the spec as an assumption | Germination is a moment, not a span. Death and wilting duplicate `is_alive` and ADR 0008's condition bands, so the same fact lives in two places and can disagree |
| **B. Six stages; separate axes for alive, condition and dormancy (recommended)** | `seed`, `seedling`, `vegetative`, `flowering`, `seeding`, `senescent` | Stage only answers "how far through its life is it". Germination is the `seed` to `seedling` transition (a `stage_changed` event). Death is `is_alive = 0`. Wilting is a condition. Dormancy is its own flag (Decision 4). Every combination is meaningful: a wilting flowering plant, a dormant seeding plant, a dead seedling | Rendering combines several axes (it has to anyway for condition) |
| C. Coarse list | 4: seed, growing, flowering, done | Least to balance | Too little for rendering, notices ("your plant has sprouted") and the seeding-stage pods trigger |

## Decision 2: annual, shrub and tree

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Annual only; perennials get their own ADR later | Linear list for the Phase 1 plant | Smallest now | ADR 0002's shrub and tree targets have nowhere to go; a later stage-list change means another constraint migration |
| **B. One stage list for every growth form; forms differ by which transitions repeat (recommended)** | Annual: one pass, seeding leads to senescence. Shrub and tree: after seeding they return to `vegetative` and cycle again; `senescent` comes only when `LONG` is used up. Stage shares per form live in the catalogue | One set of codes, one constraint, one rendering vocabulary. Perennial cycles reuse the stages they already have. A cycle counter in `state` says which flowering this is | Long-lived forms need wider `MAT` and `LONG` ranges when their first founders are authored (a catalogue change, see Consequences) |
| C. A stage list per form (sapling, mature tree, ...) | Separate codes per form | Closest to horticultural vocabulary | Many more codes and drawings; hybrids between forms (Phase 3) have no obvious stage |

### Where growth form comes from (needed for B)

| Option | For | Against |
| --- | --- | --- |
| **A. A discrete locus `GF`: `a` annual > `s` shrub > `t` tree (recommended)** | Inherits by the settled rules, like pace, so no species table (ADR 0002 rejected one). Annual dominant means crossing a tree into an annual line rarely gives a tree at once, so trees stay a deliberate lineage. Not sport-eligible, as it sets the clock (ADR 0007, 7B) | Amends ADR 0007's catalogue by one locus, as ADR 0009 did |
| B. Derived from `LONG` or `PACE` thresholds | No new locus | A small nudge could flip a plant from annual to shrub, which is a big, surprising change from a tiny mutation |
| C. A founder or catalogue attribute outside the genome | Simple for designers | It is a species table under another name; hybrids have no rule |

Adding `GF` before the first founder genome is stored keeps ADR 0009's rule that every locus is carried from the first founder. The Phase 1 founder is `GF=a` on both strings.

## Decision 3: what moves a plant from one stage to the next

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. Biological age crosses a boundary (recommended)** | Boundaries are shares of `MAT` and `LONG` for the plant's form, plus small offsets that care and traits add (deadheading, rebloom). Since wilting, dying and dormancy pause development (ADR 0008), biological age is development, and stage is a pure function of it | Path independent by construction (ADR 0001): transitions land on the step grid where the age crosses. `next_event_at` for the next stage is one division. Trivial to test with an injected clock | Size or health never directly gates a stage; care acts through pausing development and through realised size |
| B. Conditions gate transitions (size reached, health above a line) | More like a real plant | Harder to predict for notices, harder to balance, and two plants with the same age can be at different stages for reasons a gardener can't see |

### Transition rules (with 1B, 2B, 3A)

| Stage | Entry | Share (annual, starting) | Exit |
| --- | --- | --- | --- |
| `seed` | Planted | 6% of `MAT` | Germinates (`stage_changed`, detail `germinated`) |
| `seedling` | Germinated | 19% of `MAT` | Biological age passes 25% of `MAT` |
| `vegetative` | From seedling, or (perennials) after seeding | 75% of `MAT`; perennials: rest share of the cycle | Biological age reaches `MAT` (first flower), or the next cycle starts |
| `flowering` | First flower or next cycle | 60% of `LONG`, extended by deadheading (each deadhead delays seeding a little, capped at +30% of the share, and life extends by the same amount) | Seeding starts. Rebloom (ADR 0009): if expressed and `condition_average` is good, one extra flush first, adding its length to life |
| `seeding` | Flowering ends | 25% of `LONG` | Annual: senescence. Perennial: back to `vegetative`, unless `LONG` is used up |
| `senescent` | Seeding ends (annual) or `LONG` used up (perennial) | 15% of `LONG` | Death from old age |

Founder annual (expressed `MAT` 77.5, `LONG` 42.5, factor 9, growth permitted about half the time, so about 4.5 biological days per real day): seed ~1 real day, seedling ~3 days, vegetative ~13 days, flowering ~6 days (longer with deadheading), seeding ~2 days, senescent ~1.5 days; about 27 real days in all, matching the ~4-week target. Shares are tuning values in the catalogue.

Shrubs and trees: in Phase 1's fixed environment a cycle runs on a biological cycle length from the catalogue. From Phase 2 the environment port reports whether it is flowering season, and a mature perennial waits in `vegetative` until it is (gating, not rate, so the world clock still only gates). Phase 1 builds the annual path; the perennial edges are specified now so the codes and constraint don't change when a second form arrives.

## Decision 4: dormancy

Three kinds are in view: seed dormancy (before germination), drought dormancy for resurrection plants (ADR 0009, Phase 1) and winter dormancy for perennials (ADR 0002's note, Phase 2).

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. A `dormant` stage | Stage code replaced while dormant | One column says it | The plant forgets where it was; the core must store a "previous stage" to resume |
| **B. A dormancy flag in the state document; stage unchanged (recommended)** | `dormancy: null` or `{ reason, since }`, with reasons `drought` now and `winter` from Phase 2. Development pauses while dormant. Seed dormancy is simply the `seed` stage, gated by the world clock | The plant resumes exactly where it stopped. New reasons need no migration. Dormant plants are alive, so the filtered notice index still covers them | The database can't list dormant plants without reading json; nothing needs to in Phase 1 |
| C. A typed `dormancy_reason` column | Queryable | Fails ADR 0005's rule: nothing outside the core reads it yet. Add it by migration if a later phase needs it |

A resurrection plant stays dormant until watered, with no time limit: hunger doesn't build because nutrients drain on growth (ADR 0008), and old age doesn't advance because development is paused. While dormant, `next_event_at` is null unless another need falls due.

## Decision 5: death

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. `dead` as a stage code | `stage = 'dead'`, `is_alive = 0` | Matches the handoff list | Two columns say the same thing and can disagree. Rendering loses which stage the plant died in (a dead seedling and a dead flowering plant look different) |
| **B. Death is `is_alive = 0`; stage freezes at the stage it died in (recommended)** | The `died` event's detail records the cause: `neglect` (stress reached 1) or `old_age` (end of senescence); Phase 2 adds `frost` and others | One fact, one place. The remains can be drawn as they were. Cause is in the history the gardener sees | "Dead" isn't visible in the stage column alone; queries use `is_alive`, as the notice index already does |
| C. Drop `is_alive`, use the stage only | One column | Needs a migration to drop a column and rebuild the filtered index, and reverses part of ADR 0005 |

A dead plant's row and logs stay (the logs are append-only and reference it). Planting again creates a new plant. What a seeding plant leaves behind for Phase 3 (seed count in `state`) is noted but not designed here.

## Decision 6: is there anything in the state document

No migration needed for these; listed so the core's state format version 1 includes them:

`cycle` (which flowering this is, 1 for the first), `flush` (1 or 2, for rebloom), `development_offset_s` (biological seconds added by deadheading and rebloom), `dormancy` (Decision 4). Condition, stress and meters are already listed by ADR 0008.

New `plant_event` kinds: `dormant`, `revived`. `stage_changed` detail carries `from`, `to` and, for the first transition, `germinated`. `died` detail carries `cause`. `next_event_kind` gains `stage_change` for the predicted next transition.

## Decision 7: enforcing the stage codes in the database

> Amended by ADR 0011 (2026-12-10): codes held in reference tables `life_stage` and `care_action` with foreign keys; check constraints dropped.

ADR 0005 left `stage` unconstrained until this list is settled. G4 is also closed, so care action codes are settled too.

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Leave unconstrained | The core owns the codes | No migration | A typo or a stale code from an old build is stored silently and breaks replay later |
| **B. Check constraint on `plant.stage` (recommended)** | `CHECK (stage IN (...))` with the six codes | Enforced in the database whatever the data-access code does, as ADR 0005 did for UTC and append-only. Changing the list is one forward-only migration, which is the right weight for a decision that needs an ADR anyway | A new stage needs a migration |
| C. Lookup table `life_stage` with a foreign key | Classic reference data | A table to seed and maintain for six fixed codes. Labels belong in the interface, not the database |

Two small extras in the same migration (recommended):

- `ck_plant_dead_no_next_event`: `is_alive = 1 OR next_event_at IS NULL`. A dead plant predicts nothing, so the notice job can never pick one up even if the filtered index changes.
- `ck_care_event_action`: `action IN ('water', 'feed', 'prune')`, now that ADR 0008 has settled the codes. `plant_event.kind` stays open, because hidden traits keep adding kinds.

### Migration `0002_life_stages.sql`

```sql
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT ck_plant_stage
    CHECK (stage IN ('seed', 'seedling', 'vegetative', 'flowering', 'seeding', 'senescent'));
GO

ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT ck_plant_dead_no_next_event
    CHECK (is_alive = 1 OR next_event_at IS NULL);
GO

ALTER TABLE dbo.care_event WITH CHECK ADD CONSTRAINT ck_care_event_action
    CHECK (action IN ('water', 'feed', 'prune'));
GO

COMMIT TRANSACTION;
GO
```

`WITH CHECK` validates existing rows; the tables are expected to be empty (no code has written plants yet), and a dry run (`--dry-run`, ADR 0006) shows the script before it is applied. Applied through the DbUp runner, journaled in `dbo.schema_version`.

## One-person test

| Option set | Result |
| --- | --- |
| Recommended (1B, 2B with `GF` A, 3A, 4B, 5B, 7B) | Pass. Six codes, one new locus, three check constraints, no new tables or jobs. Stage is a pure function of biological age, so it is simple to test |
| 2C | Fail for Phase 1: a stage vocabulary and drawings per growth form before a second form exists |
| 3B | Pass, but notices and balancing get much harder |

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2B (growth form locus `GF`, option A), 3A, 4B, 5B, 7B** with both extras, and the shares above as starting values to tune in play. Amends ADR 0007 (adds `GF`).

Amended by ADR 0011 (2026-12-10): codes held in reference tables `life_stage` and `care_action` with foreign keys; check constraints dropped.

Amended by ADR 0017 (2026-12-19): stage shares per growth form live in the core rules file (`rules/core-rules.vNNNN.json`), not the gene catalogue; a plant keeps the shares of the rules version it was planted with. Starting shares retuned (seed 3%, seedling 12%, vegetative 85% of `MAT`) with growth milestones.

## Consequences (once accepted)

- `SPEC.md` §3.3 filled with the stage list and transition table; spec minor version bump. The Wilting-state assumption is retired (ADR 0008 made it a condition).
- `SPEC.md` §3.2 and ADR 0007's catalogue gain `GF` (amends ADR 0007); founder genome gains `GF=a` on both strings. Catalogue gets stage shares per form and a cycle length for perennials.
- When the first shrub or tree founder is authored, `MAT` and `LONG` ranges widen to fit their biology (ADR 0002's worked example). This is a catalogue change, no migration. How a blended `MAT` behaves when an annual is crossed with a tree is a Phase 3 question.
- `db/migrations/0002_life_stages.sql` written from Decision 7 and applied with the runner. `ARCHITECTURE.md` life cycle line updated to the final list.
- `SPEC.md` §5 and A5: from Phase 2 the port reports flowering season (perennial cycles) and winter (dormancy); Phase 1's test environment reports always in season.
- `KNOWN-GAPS.md`: A6 closed.
- G5 (rendering) draws six stages, each crossed with condition, dormancy and death (remains in the stage they died in).
