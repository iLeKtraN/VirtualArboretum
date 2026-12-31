# 0040. What has grown stays

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-31 that both mistakes are mended, also for the living plant ("Fix both"). How (Decisions 1 to 3) is **proposed**, and accepted when Colin merges it · Amends ADR 0020 (size after neglect)

## Context

Two mistakes in the picture (`KNOWN-GAPS.md` G22, G23), found while reviewing the front end's proposal:

- A plant's size was its full size times the average of its whole life. When the average fell, the plant shrank: in a test from 52.7 to 41.5 cm, with fewer leaves and side shoots, and nothing had been cut. ADR 0020 had accepted this ("looks slightly smaller until it recovers").
- Pruned spent flowers were open again, and fresh.

The contract says that parts keep their number for life, and that a count only falls when something happened. The front end builds on that. Both need a memory: from its state alone a plant can't tell how big it was, or how many heads were cut.

## Decision 1. How a plant keeps its size

| Option | For | Against |
| --- | --- | --- |
| A. Leave the average out of the size | No memory, no migration | A plant kept badly gets as big as one kept well. That is a rule of the game, not a mistake in the picture |
| B. Keep the greatest height, leaf pairs, side shoots and flowers | Exact for each part | Four numbers that have to agree, and more with every new part |
| **C. Keep one number, the share of its full size the plant has been given** | One number for every part. Good care can still raise it | Neglect after full leaf no longer makes the plant smaller, except by lasting loss |
| D. Work it out from the whole life each time | Nothing stored | The page asks every minute, and a shrub lives for years |

**C.** The share follows the plant's average up at any time. It follows it down only as fast as the plant grows, so that no part gets smaller, and not at all once a part is complete, which is first the leaves ("full leaf"). A neglected plant stops growing. Lasting loss (dying growth, cuts into healthy growth) still takes size, as before.

Watered every 3.5 days, the first annual now reaches 97% of its size instead of 95%, and every 4 days 88% instead of 85%.

## Decision 2. Where pruned flowers go

They are gone. The plant remembers how many heads were cut in this flowering, and the looks give that number as `flowers.pruned`. Buds, open, spent and pods count only the heads still there. A cut takes the heads that are more spent than not, and at least one.

**New buds follow** (Colin, 2026-12-31: "as it does on many real plants. That would be a default"). While the plant is in flower, a new head grows for every one that was cut, one after another: 8% of its heads in a biological day, about twice as fast as an annual's flowers fade. They are numbered after the others. Cut after its flowering, a head has no successor. A plant in flower is never bare: when its last head is cut, one is there at once.

How many heads follow is to be a gene, `NBD`, an amount from 0 (none) to 1 (one for each), with 1 as default. A yes/no gene would know two kinds of plant only, and one mutation would switch between them; an amount blends like the other measures. The gene is proposed in `contract/drafts/plant-language.md` and comes with that language (ADR 0039). Until then every plant has the default.

## Decision 3. Where both are kept

| Option | For | Against |
| --- | --- | --- |
| A. In the `state` document, as format version 2 | Beside the rest of the state | A new format, an upgrader and a new check, for the first plant that is alive |
| **B. Three columns beside it, as `rested_hours` and `woke_at`** | Format version 1 stays as it is. No existing value changes | A small migration |

**B**, migration `0022_growth_stays.sql`. A living plant from before has no share yet, so at its next catch-up its life is worked out once from its care log, as the replay does, and the numbers are taken from that. If that life doesn't end exactly in the saved plant, it goes on from its average.

## Consequences

- No rule of life changes: stress, health, stages, lifespan and events are step for step as before. The test over 84 annual lives compares them with the program from before.
- An old plant that is already dead is still drawn by its average in the garden, and by its real growth in the replay.
- A plant that flowers for years keeps the best share it had, so neglect in a later year shows as lasting loss and fewer good days, not as fewer flowers. ADR 0039 has to look at this again.
- The API won't start without migration 0022. It comes after 0021, which waits (G25), so both are applied together, with Colin's own go-ahead.
