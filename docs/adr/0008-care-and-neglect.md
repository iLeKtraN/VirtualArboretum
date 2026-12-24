# 0008. Care and neglect: actions, needs, wilting and death

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin)

Answers `KNOWN-GAPS.md` G4 and fills `SPEC.md` §4 and §4.1 once accepted. Builds on ADR 0001 (lazy catch-up, path independence, `next_event_at`), ADR 0002 (compression), ADR 0005 (state document, `care_event`, `plant_event`) and ADR 0007 (the `VIG`, `DRT`, `NUT`, `TRI`, `CARN` and `LUM` genes). No code is written until this ADR is accepted.

## Context

Settled and not reopened:

- **Starting slice:** the gardener comes back regularly to tend the plant, like a virtual pet. It grows and flowers, or wilts and dies, depending on that care.
- **Two clocks:** the world clock gates the biological clock and never sets its rate.
- **Path independence (ADR 0001):** visiting more often never changes a plant's life; only care does. Care is applied at the world time the server received it, inside the step walk.
- **Persistence (ADR 0005):** needs and stress live in the core-owned `state` json, so tuning needs no migration. `care_event.action` and `plant_event.kind` are codes with no check constraint.
- **Hidden traits (ADR 0007, Colin 2026-12-10):** hidden traits surface slowly and stay rare surprises over time.

Phase 1 acceptance criteria this must meet (Spec §9): neglect leads to wilting and, if continued, death; care changes the outcome in a visible way.

The game-feel question underneath: **how often should a gardener have to visit, and how forgiving is a missed day?** At the global factor of about 9 the annual lives about 4 real weeks.

## Decision 1: which care actions Phase 1 has

| Option | Actions | For | Against |
| --- | --- | --- | --- |
| A. Water and feed | 2 | Smallest; covers survival | Nothing for the gardener to do but top up meters. Little shaping of the outcome |
| **B. Water, feed, prune (recommended)** | 3 | Prune gives a choice, not just a top-up: deadheading lengthens flowering, trimming wilted growth speeds recovery. Every action has something to act on in the fixed environment | Prune needs a rule for what it removes |
| C. Water, feed, prune, shelter | 4 | All four candidates from the handoff | Phase 1's fixed environment has day and night but no frost, heat or weather, so shelter has nothing to protect from. It belongs with seasons (Phase 2) or weather (Phase 5) |

Shelter is deferred, not dropped: it is noted for the Phase 2 spec.

## Decision 2: how needs are tracked

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. Meters in the state document (recommended)** | `hydration` and `nutrients`, 0 to 1 (hydration can go above 1 when waterlogged). Care fills them; time and growth drain them at rates set by genes and the environment | Easy to show the gardener, easy to predict when the next need falls due (`next_event_at`), easy to test | Two numbers to balance |
| B. Time since last care | "Watered 2 days ago" compared with a gene-set interval | Simplest maths | Can't express a part-watering, over-watering or the carnivory nutrient top-up |
| C. Soil as part of the environment | The port owns soil moisture and nutrients; the plant draws from them | Natural for Phase 4 shared ground | Care would write through the port into the environment, which Phase 1 doesn't need and the port contract doesn't yet allow |

## Decision 3: which clock drains each need

This decides how often the gardener must visit.

| Option | For | Against |
| --- | --- | --- |
| A. Both drain on biological time | One clock for everything | At factor 9 a plant would dry out in hours of real time. Daily visits would never be enough |
| B. Both drain on world time | Visit rhythm independent of the factor | Feeding would not track growth: a plant paused at night would still use food |
| **C. Water on world time, nutrients on biological growth (recommended)** | Matches the real thing: soil dries by the hour whatever the plant is doing, and food is used as the plant grows. Retuning the global factor doesn't change how often to water. Nutrients follow pace, so a fast tree eats faster | Two drain rules |

The base drying rate comes from the environment port (a fixed evaporation value in the test environment), so Phase 2 seasons and Phase 5 weather can change it without touching the plant core. This adds one input to the port draft (A5), alongside soil nutrients from ADR 0007.

## Decision 4: how neglect builds up

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Thresholds | Hydration below a line means wilted; below another means dead | Simplest | Harsh and twitchy: a plant one hour late is dead, one hour early is fine. No memory of past neglect |
| **B. Stress accumulator with hysteresis (recommended)** | One `stress` value, 0 to 1. It rises while any need is unmet (dry, hungry, waterlogged) and falls, faster with higher `VIG`, while all are met. Conditions follow stress bands: healthy, stressed, wilting, dying, dead. Recovering needs stress to fall a margin below the line it crossed, so the plant doesn't flicker between states | Forgiving to short lapses, firm about long ones. Repeated neglect is remembered. One value for rendering, notices and history | Bands and rates to tune |
| C. Health points | Each lapse deducts points; care restores them | Familiar from games | Lapses become discrete hits rather than time spent neglected, which fits lazy catch-up less well |

### Condition bands (with B)

| Condition | Stress | What happens | Recoverable? |
| --- | --- | --- | --- |
| Healthy | below 0.25 | Normal growth | n/a |
| Stressed | 0.25 to 0.5 | Leaves droop slightly; growth continues | Yes, quickly |
| Wilting | 0.5 to 0.8 | Visibly wilted; biological development pauses; gardener notified | Yes, with care; leaves some damaged growth to prune |
| Dying | 0.8 to 1 | Browning; urgent notice | Yes, but scars remain and realised size drops |
| Dead | reaches 1 | `died` event; final | No |

Pausing development while wilting is a core rule about the plant's own condition. The world clock still only gates; it does not set the rate.

## Decision 5: how forgiving full neglect is (starting targets)

Timings for the founder genome with no care at all, in real time. Tuning values.

| Option | Stress starts | Wilting | Death | Visit rhythm |
| --- | --- | --- | --- | --- |
| A. Demanding | ~1 day | ~1.5 days | ~3 days | Daily, no slack |
| **B. Forgiving (recommended)** | ~2.5 days | ~4 days | ~7 days | Water every 2 to 3 days, feed about weekly; a missed weekend wilts but survives |
| C. Lenient | ~4 days | ~7 days | ~14 days | Twice a week. Death is rare, so neglect barely matters within a 4-week life |

With B, a well-watered plant never wilts; full neglect kills it in about a quarter of its life, so neglect matters, but one busy day doesn't. `DRT` and `TRI` stretch the drying time, `NUT` speeds hunger, `VIG` slows stress and speeds recovery. A holiday mode is not in Phase 1.

## Decision 6: over-care

| Option | For | Against |
| --- | --- | --- |
| A. No penalty; excess is wasted | Can't hurt the plant by caring | Spamming the button is the best play; no judgement involved |
| B. Hard cooldowns on each button | Prevents spamming | Feels like a game timer, not a plant. Hides the reason |
| **C. Natural penalties, no cooldowns (recommended)** | Watering a moist plant waterlogs it (hydration above 1 adds stress, as root rot would). Feeding past full burns roots (adds stress). Pruning beyond what is spent or damaged cuts healthy growth (small stress, smaller realised size). The plant teaches the gardener | The interface should show moisture so the penalty is fair |

Retried taps are already safe: `care_event.client_request_id` (ADR 0005) stops a double send counting twice.

## Decision 7: how care shapes the outcome beyond survival

| Option | For | Against |
| --- | --- | --- |
| A. Care only prevents harm | Simplest | A perfectly kept plant looks the same as a barely kept one. Weak on "care changes the outcome in a visible way" |
| **B. Condition over life shapes the result (recommended)** | The core keeps a running average of condition. A well-kept plant reaches its full `HGT` potential, flowers more and flowers longer (and deadheading extends flowering further); a neglected one stays small with few flowers. Genes set the potential; care decides how much of it shows | One more state value |
| C. Care earns points or rewards | Gamey motivation | Not a pet; adds a scoring system Phase 1 doesn't need |

## Decision 8: does care affect hidden traits?

Raised by Colin's note: hidden traits should surface slowly and stay rare surprises.

| Option | For | Against |
| --- | --- | --- |
| **A. No link (recommended)** | Rarity stays exactly what ADR 0007 tuned, so surprises stay rare. Gardeners can't farm mutations by neglecting or over-caring | Care has no genetic side |
| B. Stress raises the sport chance (as stress can in real plants) | Realistic | Gardeners would starve plants on purpose to farm sports, and novel traits would surface far faster than intended |
| C. Good care raises the sport chance | Rewards care | Same rarity problem, the other way round |

With A, care touches novel traits only through effects ADR 0007 already set: a sticky-trap (`CARN`) plant tops up its own nutrients when they run low, and a glowing (`LUM`) plant's small vigour cost makes it a little less forgiving. Prune also offers one deliberate choice: a sport branch is never pruned by deadheading or trimming, only if the gardener explicitly chooses that branch, so a rare discovery can't be lost by accident.

## Proposed care rules (recommended options)

| Action | Effect | Over-use effect | Cooldown |
| --- | --- | --- | --- |
| Water | Hydration to full (1.0) | Above full: waterlogged, adds stress until it drains | None |
| Feed | Nutrients up by about 0.6 | Above full: root burn, adds stress | None |
| Prune | Removes spent flowers (extends flowering) or wilted growth (faster recovery); a sport branch only if chosen | Cutting healthy growth: small stress, smaller realised size | None (nothing left to prune) |

`care_event.action` codes: `water`, `feed`, `prune` (with `parameters` naming the target: `spent_flowers`, `damaged`, or a `branch_key`). New `plant_event` kinds: `stressed`, `wilted`, `recovered`, `dying`, `died` (most already listed in ADR 0005). `next_event_at` predicts the next of: needs water, needs food, condition change, stage change, so notices can say "your plant will be thirsty tomorrow evening".

### State document additions (core-owned, no migration)

`hydration`, `nutrients`, `stress`, `condition` (healthy to dead), `condition_average` (for realised size and flowering), `spent_flowers`, `damaged_growth`.

### Gene and environment inputs

| Input | Used for |
| --- | --- |
| `DRT`, `TRI` | Slow the drying rate |
| `NUT` | Nutrient use per biological day |
| `VIG` | Stress rise and recovery speed |
| `CARN` | Self-feeding when nutrients are low |
| `LUM` | Small vigour cost |
| Port: evaporation | Base drying rate (fixed in Phase 1) |
| Port: soil nutrients | Whether `CARN` can feed (ADR 0007) |

## One-person test

| Option set | Result |
| --- | --- |
| Recommended (1B, 2A, 3C, 4B, 5B, 6C, 7B, 8A) | Pass. Three actions, two meters, one stress value, all inside the core's state document. No jobs beyond ADR 0001's notice job, no migration |
| 1C | Pass, but shelter has nothing to do until Phase 2 |
| 2C | Fail for Phase 1: needs a writable environment port |

## Data and schema consequences

None. Everything lives in the `state` json and the existing `care_event` and `plant_event` logs.

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2A, 3C, 4B, 5B, 6C, 7B, 8A**, with the bands, timings and care rules above as starting values, to be tuned in play. ADR 0009 (accepted 2026-12-10) adds one exception: a resurrection plant goes dormant instead of dying when dryness alone would kill it.

Amended by ADR 0020 (2026-12-24): nutrients above 1.0 also wash out over world time, so one mistimed feed can't trap a wilting plant. ADR 0020 also sets the formulas and starting values.

## Consequences

- `SPEC.md` §4 care table and §4.1 neglect filled from this ADR; spec minor version bump.
- `KNOWN-GAPS.md`: G4 closed. Shelter noted for the Phase 2 spec. A5 (port draft) gains evaporation and soil nutrients.
- `SPEC.md` §3.3: wilting pauses development; this confirms the Wilting state reachable from any living stage (A6).
- `SPEC.md` §7: the interface shows hydration and condition so over-care penalties are fair.
- G5 (rendering) gains drooping, wilting, browning and pruned states to draw.
