# 0021. Sports and trait discovery

Date: 2026-12-24 · Status: **Accepted** 2026-12-24 (Colin)

Settles how a mutated branch (a sport) is chosen and when a hidden trait counts as discovered, which closes `KNOWN-GAPS.md` G12. This is step 9 inside a step in ADR 0017, the last part of the plant core.

## Context

Settled and not reopened:

| Source | What it fixes |
| --- | --- |
| ADR 0004, 0007 | A sport changes one locus on one branch. Only appearance and hidden-trait loci can change. 1 in 20 plant lives has a sport; 1 in 50 sports switches on a dormant trait |
| ADR 0008 | Care never changes the odds. A sport branch is cut only if the gardener chooses it |
| ADR 0009 | A trigger (night, stress and so on) decides when a carried trait shows, never whether it arises. Tapping a leaf is read-only and writes no `care_event` |
| ADR 0015 | `discovered_traits` remembers what has been announced; `removed_branches` what was cut |
| ADR 0017 | Whether and when a sport appears is drawn once at planting, between the end of `seedling` and the end of `flowering`. A trait is discovered the first time its trigger is met |

**What the check found.** I worked through every possible sport of the founder `annual-01`. Of the 24 loci an ordinary sport can pick, most are parameters of dormant traits or recessive pieces, which change nothing anyone can see. **About 9 sports in 10 would be invisible**, yet each would send an "important" notice that a branch has mutated.

A well-kept annual lives about 26 days, so one gardener with one plant sees about 14 lives a year. "Years" below means years of continuous play at that pace, on average.

## Decision 1: what a sport can change

| Option | A branch you can see | Sticky traps | Dormant trait (glow and so on) | For | Against |
| --- | --- | --- | --- | --- | --- |
| A. Any of the 24 loci, as written | About 1 in 170 lives (12 years) | 1 in 980 (71 years) | 1 in 1,000 (72 years) | Nothing to change | "1 in 20" means almost nothing in play. Invisible sports either send a puzzling notice or are thrown away |
| B. Only changes that show | 1 in 20 (17 months) | 1 in 100 (7 years) | 1 in 1,000 | A sport is always something to see. One rule | Sticky traps become ten times as common as ADR 0014 settled on |
| **C. Only changes that show, with hidden traits kept rare (recommended)** | 1 in 20 (17 months) | 1 in 1,000 (72 years) | 1 in 1,000 | A mutated branch is a real event, while hidden traits stay as rare as Colin asked for on 2026-12-09 | One more number in the rules file |

With C, a sport is one of three kinds:

| Kind | Share of sports | Founder's possible results |
| --- | --- | --- |
| Appearance: flower colour, petal form, leaf form or leaf glands | 48 in 50 | Yellow flowers, double flowers or flat leaves, equally likely |
| Completes a hidden trait the plant is one change away from | 1 in 50 | Sticky traps |
| Switches on a dormant trait, split by the catalogue's weights | 1 in 50 | Glow, mimicry, touch-closing, night fragrance, condition colours, thorns |

If a plant has nothing in the second kind, the sport is an appearance change. An appearance change never completes a hidden trait by accident.

**Those hidden-trait odds are long for one gardener.** With one plant, either kind turns up about once in 36 years. That follows from the rarity accepted so far, and it improves with several plants (Phase 3) and many gardeners (Phase 4). If hidden traits should be seen in Phase 1, raise the two 1-in-50 shares. For example, 1 in 5 each gives a hidden trait about every 4 years. The shares are tuning, so they can change later without a new ADR.

## Decision 2: when touch-closing leaves are discovered (G12)

The trait shows when the gardener taps a leaf. A tap writes nothing, so the plant can't know it happened.

| Option | For | Against |
| --- | --- | --- |
| A. Announce it when the trait appears | Nothing new to store | Gives the surprise away before anyone taps |
| **B. Record the first tap that makes leaves close (recommended)** | The gardener finds it by touching the plant. Later taps, taps on other plants and visitors' taps still write nothing | One new action code, `touch`, in the care log (a small migration). Amends ADR 0009's "writes no `care_event`" for that one tap |
| C. Mark it discovered straight in the plant's state | No new action code | The care log alone would no longer reproduce the plant's record, which breaks how catch-up works |

A gardener who never taps never finds it, though the notice that a branch has mutated is a hint to look closer.

## When each trait counts as discovered

The first step in which the plant is alive, not dormant, and this holds. A sport must have appeared and not been cut.

| Trait | Discovered when |
| --- | --- |
| Sticky traps | From `seedling` on |
| Glow | First night from `seedling` on |
| Night fragrance | First night in flower |
| Condition-coloured leaves | First move out of healthy, from `seedling` on |
| Stress thorns | First time stressed or worse, from `seedling` on |
| Mimicry, iridescent petals | First flower |
| Full-moon bloom | In flower within 0.10 of full moon |
| Crystal sap | First pruning of any kind |
| Resurrection | Going dormant |
| Follows the sun | First daylight from `seedling` on |
| Weeping or corkscrew form | From `vegetative` on |
| Rattling or popping pods | `seeding` |
| Rebloom | The second flush starts |
| Touch-closing leaves | Decision 2 |
| Frost patterns, warns neighbours, ant guards | Not in Phase 1 (ADR 0009) |

## Small rules to confirm

| # | Rule |
| --- | --- |
| T1 | A change to flowers waits for the first flower, if drawn earlier, so the notice and the sight arrive together |
| T2 | Cutting a sport branch costs the same as any healthy cut (a little stress and size). It can't be undone, so the interface must ask first |
| T3 | On a sport branch, only sticky traps affect the plant's life (at a quarter strength, ADR 0020). Everything else on a branch is for show |
| T4 | One sport per life. Its `branch_key` is `sport-1`; where it sits on the plant is decided with rendering (G5) |
| T5 | A sport that appears and a trait it reveals are two events. If they fall in the same step, the host sends one notice |
| T6 | A dormant trait that needs two steps to activate never uses up a sport, since its first step shows nothing. Such traits wait for breeding (Phase 3) |
| T7 | `next_event_at` never reveals a coming sport or discovery (ADR 0017 5b), so a prediction skips both |

## Data and schema consequences

- Rules file: a `sports` group with the share that completes a hidden trait. `core-rules.v0001.json` is amended in place, since no plant has been planted under it. The sport chance and the dormant-trait share are already in the catalogue.
- Decision 2B: one forward migration adds `touch` to `care_action`. It is applied to the real database only after Colin's go-ahead.
- `plant_sport`, `has_sport` and the state document already hold the rest. No format change.

Two details settled while building:

- A sport never completes the rebloom trait. A second flush belongs to the whole plant, so on a branch it would show nothing.
- The core works a plant's sport out again from its seed on every catch-up, so nothing extra is stored. `plant_sport` is the record for display and history.

## One-person test

Pass. A few keyed draws, one table of conditions and one lookup row. No new dependency or service.

## Decision

**Accepted by Colin, 2026-12-24: 1C, 2B**, and T1 to T7. Amends ADR 0007 and 0009.

## Consequences

- `SPEC.md` §3.2 gains the kinds of sport and the discovery table; G12 closes.
- ADR 0007 and 0009 gain a note: sports pick only changes that show, and two-step traits take no sport.
- ADR 0009 gains a note for the recorded first tap.
