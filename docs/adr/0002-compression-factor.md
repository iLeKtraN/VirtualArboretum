# 0002. Compression factor for the biological clock

Date: 2026-12-09 · Status: **Accepted** 2026-12-09 (Colin)

Answers `SPEC.md` §2.1 and `KNOWN-GAPS.md` G1 once accepted.

## Context

Settled: a real-time world clock (seasons, day/night) gates a compressed biological clock. While growth is permitted, biological time runs faster than real time by a compression factor. Open: what that factor is, and whether it is one value or varies by species or life stage.

Two things make this question smaller than it looks:

1. **Species and stage differences can live in the genome as biological durations.** If the genome says "vegetative stage lasts 40 biological days", one global factor converts that to real time. A per-species or per-stage factor would then just be a second knob doing the same job as stage durations.
2. **The gate eats into real time.** If growth is only permitted in daylight, a plant grows roughly half of each real day, so the effective speed-up is about half the factor. From Phase 2, winter may pause growth entirely. The factor has to be chosen with the gate in mind.

So the real design question is a game-feel one: **how long, in real time, should one plant's life last for a gardener who visits daily?**

## Options

| Option | How it works | For | Against |
| --- | --- | --- | --- |
| **A. One global factor (configuration)** | A single value in app configuration. Stage durations live in the genome in biological time. | One knob, one meaning. Species variety comes from the genome, so hybrids (Phase 3) inherit durations by the settled genetics rules with no extra rule. Tuning is a config change. Easy to explain to players. | Cannot make one stage faster without changing the genome's duration for it (which is arguably the right place anyway). |
| **B. Global factor + per-species factor** | A species table holds a multiplier. | Lets a tree and a flower share a rough real-time lifespan despite very different biology. | "Species" is blurry once hybrids exist: what is a hybrid's factor? It needs its own inheritance rule, i.e. it becomes a gene. Adds a species entity Phase 1 does not otherwise need. |
| **C. Global factor + per-stage multiplier in the genome** (the current Spec assumption) | Genome carries a multiplier per stage. | Tune slow stages (e.g. seed dormancy) without touching biology. | Overlaps with stage durations: two numbers per stage that multiply together. Harder to reason about and to balance. |
| **E. Global factor + inheritable pace gene** (added 2026-12-09) | A continuous "pace" gene scales the rate per plant: an annual has pace 1, a shrub or tree a higher pace. Effective factor = global factor × pace. | Covers plants with very different lifespans without a species table. Hybrids blend pace by the settled continuous-gene rule, so no new inheritance rule. One number per plant instead of rescaling every stage duration. | One more gene to balance. A fast tree is "loose genetics" rather than biology, which the settled genome decision allows. |
| **D. No factor: real-time durations** | Genome states stage durations directly in real time. | Simplest maths. | Reopens a settled decision (the compressed biological clock). Loses the clean split between biology and game pacing. Not recommended without an ADR to change the settled table. |

### Picking the number (for option A or C)

Factor ≈ biological lifespan ÷ (target real lifespan × share of real time when growth is permitted).

Worked example for an annual-like first plant with a ~120 biological-day life, growth permitted ~50% of the time (daylight only):

| Target real lifespan | Factor |
| --- | --- |
| 1 week | ~34 |
| 2 weeks | ~17 |
| 4 weeks | ~9 |
| 3 months | ~3 |

### Longer-lived plants (shrubs, trees)

Raised by Colin 2026-12-09: a factor of ~9 suits an annual, but what about shrubs and trees?

It does not suit them on its own. Two effects stack against long-lived plants:

1. Their biological lives are far longer: a shrub may take 2 to 5 years to first flower, an oak 20 to 40 years to first acorns.
2. From Phase 2, real seasons gate growth. A tree that only grows in the growing season and in daylight grows for roughly a quarter of real time, so a factor of 9 is only about 2 in practice.

| Plant (biological time to first flowering) | At factor 9, daylight and season gating | Real time |
| --- | --- | --- |
| Annual, ~3 months | ~9 × 0.5 (no winter in its life) | ~3 weeks |
| Shrub, ~3 years | ~9 × 0.25 | ~16 months |
| Tree, ~25 years | ~9 × 0.25 | ~11 years |

Also, flowering and fruiting are seasonal, so once mature a tree flowers once per *real* year whatever the factor. Engagement then comes from the seasonal rhythm and from seed it produces, not from the march through stages.

So the factor needs to vary per plant. Options B, C and E all do that; E (a pace gene) does it with the least new machinery and inherits cleanly. The design targets become per growth form, for example: annual completes its life in ~4 weeks; shrub first flowers in ~2 to 3 months; tree first flowers in ~6 to 12 months and then lives on for years as a long-term anchor of the garden. Colin accepted these targets on 2026-12-09 as starting values, to be tuned in play.

Tests and demos do not need a special factor: the core takes an injected clock, so a test can jump months instantly.

## One-person test

All options pass. B adds an entity to maintain; C adds balancing effort. A is the least to maintain.

## Data and schema consequences

Indicative only.

| Option | Consequence |
| --- | --- |
| A | Factor in configuration, not in the database. Genome holds stage durations in biological time. **Plant stores accumulated biological age** (not derived from planted time × factor), so changing the factor later affects only future growth and never makes a living plant jump stages. Optionally record the factor in effect on each checkpoint for debugging. |
| B | A `species` table with a factor column, a species reference on each plant, and an inheritance rule for hybrids. |
| C | Per-stage multipliers stored with the genome (one more value per stage). |
| E | As A, plus a pace value in the genome (one gene). No species table. |
| D | Real-time durations in the genome; biological age column becomes redundant. |

The "store accumulated biological age" point applies to A, B and C, and fits ADR 0001 option A (checkpointed catch-up) directly.

## Decision

**Accepted by Colin, 2026-12-09** (after the shrubs and trees revision): **E, one global factor in configuration plus an inheritable pace gene**, with stage durations in biological time in the genome. This replaces the Spec's current assumption (C). The global factor follows from the annual's target lifespan (candidate **~9**); each growth form's pace follows from its own target (see the longer-lived plants section). Phase 1's single plant can be an annual with pace 1, so the pace gene costs nothing until a second growth form arrives, but the genome reserves it from the start.

## Consequences

- `SPEC.md` §2.1 answered; §3.2 genome gains stage durations (biological time) and a pace gene; §3.3 stage table's "typical biological duration" column becomes genome-driven; §3.4 states the factor and that it is configuration.
- `KNOWN-GAPS.md` G1 closed; the target real lifespan is recorded as a tuning value, not a gap.
- Phase 2: winter gating may pause growth for months. Whether a plant overwinters, goes dormant or dies is a Phase 2 spec question, noted now so it is not a surprise.
