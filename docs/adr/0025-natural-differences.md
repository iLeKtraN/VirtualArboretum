# 0025. Natural differences between plants

Date: 2026-12-24 · Status: **Accepted** 2026-12-24 (Colin): 1B, 2B, I1 to I6

Answers `KNOWN-GAPS.md` G19. Colin asked whether plants of the same kind are identical, and chose small natural differences (2026-12-24). This settles what differs and by how much. 
## Context

As built, two plants with the same genes, planting time and care live the same life. They are drawn a little differently (ADR 0024, D1), and about 1 in 20 has a mutated branch (ADR 0021). There is one kind of seed until breeding (Phase 3), so one plant after another would reach the same height and flower on the same day.

Settled and not reopened: genes decide a plant's nature (ADR 0007), the same genome, seed and care give the same life (SPEC §9), a plant keeps the rules it was planted with (ADR 0017), and its random seed is never sent to the page (ADR 0023).

The numbers below come from the real core: 150 simulated lives of `annual-01` for each size, all watered every 2 days and fed every 7. Today each is 65 cm tall, flowers on day 17.1 and dies on day 26.3.

## Decision 1: what differs

| Option | For | Against |
| --- | --- | --- |
| A. Height only | Simplest. Nothing about timing changes | Lives still run to the same day |
| **B. Height, time to first flower, and time from first flower to death (recommended)** | Differences you can see: a tall one, an early one, one that lasts. Care works the same for every plant, so what you learn stays true | Dates can't be guessed exactly from the last plant |
| C. As B, plus thirst and hunger | Closest to nature: some plants drink more | At 5% the time between waterings moves by only about 3 hours, so it is hardly noticed, yet care becomes harder to learn |

The three in B are drawn separately, so a tall plant isn't always a late one.

## Decision 2: how much

Each value is the plant's genes times a factor drawn once. Most plants fall near the middle, and none goes beyond three times the size named here.

| Option | Height, 9 plants in 10 | First flower | Death | Two plants in a row differ by about |
| --- | --- | --- | --- | --- |
| A. Subtle, 3% | 62 to 68 cm | day 16.1 to 18.0 | day 25.2 to 27.2 | 2 cm, half a day |
| **B. Noticeable, 5% (recommended)** | 60 to 70 cm | day 15.2 to 18.3 | day 24.3 to 28.1 | 4 cm, a day |
| C. Strong, 8% | 57 to 73 cm | day 14.3 to 19.1 | day 23.2 to 29.0 | 6 cm, a day and a half |

A would pass unseen by someone growing one plant at a time. With C, chance starts to hide genes, which matters once breeding begins: two parents 8 cm apart could swap places by luck.

## Smaller rules

| # | Rule |
| --- | --- |
| I1 | The factors come from the plant's own random seed, each under its own name. They are worked out when needed, so nothing new is stored and no migration is needed. The same seed always gives the same plant |
| I2 | The size is in the rules file (`individuality`). `core-rules.v0001.json` is amended in place, since no real plant has been planted under it. A later change holds only for plants planted after it |
| I3 | Differences are not inherited. Breeding (Phase 3) passes on genes only: a plant whose genes say 80 cm has tall offspring, one that reached 69 cm by luck does not |
| I4 | A seed packet describes the kind ("about 65 cm tall, about 27 days"), not the plant to come. The page says nothing about a plant's own factors; the gardener finds out by growing it |
| I5 | Care still acts as before, on top of the plant's own height. The number of flowers follows the height, as now |
| I6 | The odds of a mutation or hidden trait don't change |

## Text in the spec

> **Natural differences (`adr/0025-natural-differences.md`):** each plant's height, time to first flower and time from first flower to death differ from its genes' values by its own fixed factors, typically up to 5%, drawn from its random seed. They are not inherited.

## Consequences

- `PlantLife` applies the factors to `HGT`, `MAT` and `LONG` when it sets up a life, and the seed packet leaves them out.
- Tests that expect exact days use the rules with the size set to 0. New tests check the spread and that the same seed gives the same life, and the random-schedule tests run with the differences on.
- Best done before the first real seed is planted, so that every real plant has it.
