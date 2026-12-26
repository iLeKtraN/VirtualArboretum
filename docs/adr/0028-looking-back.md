# 0028. Looking back on a plant (Phase 1b)

Date: 2026-12-25 · Status: **Proposed**

Settles the open points of E1 (growth replay), E2 (field journal) and E3 (guesses) in `docs/spec/engagement.md`. What would be built is in `docs/spec/phase-1b.md`. No code is written until that is approved.

## Context

The database keeps everything a plant's life depends on: its genome, its own seed, when it was planted, the rules version it was planted under, and every care event. It keeps only the latest state, not the earlier ones.

What was tried on 2026-12-25, with throwaway code:

- Three simulated lives of 26 to 27 days, lived hour by hour with irregular care, were worked out again from the care log alone. **Every hour's picture came out identical.**
- Working out one whole life took about 10 milliseconds. Its 650 hourly pictures are about 240 KB as text and 3.4 KB compressed.
- Under later rules that dry a plant out 40% faster, the same three care logs gave plants 3 to 5 cm shorter, and one lived a day longer. So a rules change would rewrite the past.
- On a computer slowed down six times, to stand in for an older phone, the drawing still ran at 48 pictures a second. No real phone was tried.
- The background would change between day and night 52 times in a 27-day life. In a replay of 30 seconds that is a flicker of almost two changes a second.

## Decision 1: where the pictures come from

| Option | For | Against |
| --- | --- | --- |
| **A. Worked out again from the care log each time** | Nothing new to store or keep in step. Works for every plant so far, including the one alive now. Proved exact today | When the rules, the environment or the compression factor change, it needs to know what was in force when. Only one version of each exists so far |
| B. A picture stored every hour as the plant grows | Always shows what was seen, whatever changes later | A new table that grows with every plant, and a second record of the same life. Plants from before need A anyway |
| C. A while the plant lives; the finished replay is stored when it dies | Finished lives are safe from later changes, for about 4 KB each | Both ways to build. A change during a life still needs what A needs |

With A, a change to any of the three has to come with a record of when each plant started living by it. That is written into the rules for such changes now (KNOWN-GAPS G21) and built only when the first change comes. As a check, a replay must end where the saved plant is. If it doesn't, the page says that it may differ from what was seen.

## Decision 2: how a replay starts

| Option | For | Against |
| --- | --- | --- |
| A. By itself when the gardener returns | Nobody misses it | Stands between the gardener and a thirsty plant. Movement nobody asked for |
| **B. On a tap: a line above the plant says what changed, such as "Since Thursday: 4 cm taller, first flower open", with a button to watch** | The plant as it is now comes first. The line is useful without watching | One more tap |

## Decision 3: where the journal is

| Option | For | Against |
| --- | --- | --- |
| **A. The history page becomes the journal: pressed drawings, notes, events and care by day, with the replay at the top** | One place to look back. One page to keep | A longer page |
| B. A page of its own beside the history | Notes and drawings aren't lost among the care | Two pages about the same days |

## Decision 4: changing notes

| Option | For | Against |
| --- | --- | --- |
| A. A note can't be changed, like the care log | A true record of what was thought at the time | A typing mistake stays for ever |
| **B. A note can be edited and deleted. An edited one says so** | They are the gardener's own words, and nothing depends on them | The first version is gone |

## Decision 5: what can be guessed

| Option | For | Against |
| --- | --- | --- |
| A. The day of the first flower | One simple question | Over after about 18 days |
| **B. The day of the first flower, the greatest height, and how many days it lives** | Something to look forward to until the end. All three differ from plant to plant (ADR 0025) and depend on care | The last one asks about the plant's death. Each can be skipped |
| C. B, and the colour and form of the flowers | More to guess | The seed packet already shows them. They become interesting with seedlings of unknown parents (Phase 3) |

## Decision 6: help with a guess

| Option | For | Against |
| --- | --- | --- |
| A. None | Pure guessing | The packet has already told the height and lifespan, so this would only hide what was shown |
| **B. What the seed packet said, and what the gardener's own earlier plants did** | Rewards having looked closely. Reveals nothing new | The first plant has no earlier ones, so its flower is a real guess |
| C. The average for its kind | Easier | Adds a hint for the first flower, which the page doesn't give now |

## Recommendation

**1A, 2B, 3A, 4B, 5B, 6B.** The smaller points are P1 to P17 in the spec.

## One-person test

Two small migrations and no new dependency or service. Most of the drawing and all of the ageing exist already. Built in three parts, each useful alone: replay (no migration), journal, guesses.

## Consequences

- The core gains a way to walk a life and give its picture at each hour. A test compares it with lives lived in random pieces, as the ageing tests do now.
- Migration 0013 adds `plant_note`. Migration 0014 adds `plant_guess` and the lookup table `guess_kind`. Each needs Colin's go-ahead before it is applied to the real database.
- G21: before the first new rules version, environment change or new compression factor, record per plant when it takes effect.
- Notes hold personal words. They are in the database and its backups, which aren't encrypted (ADR 0026).
