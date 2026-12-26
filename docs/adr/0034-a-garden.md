# 0034. A garden (Phase 3)

Date: 2026-12-25 · Status: **Accepted** 2026-12-26 (Colin): 1B, 2C, 3A, 4C, 5B, 6B, 7A, S1 to S8

The first choices for Phase 3. They set its scope and what its spec has to describe. No code is written from this until the choices are made and that spec is approved.

## Context

Already settled or agreed:

- Several plants for each gardener, with pollination and hybrids inside one garden (`PLAN.md`).
- Each parent passes on one string, with one allele picked for each gene. A gene mutates in 1 of 200 seeds (ADR 0003, 0007). With 45 genes, that is about one seed in five with some mutation, most of them hidden.
- A herbarium, a family tree and named varieties (`spec/engagement.md`, E4 to E6). Being away is never punished except by what neglect does to the plant.
- Outdoors and a greenhouse, which "has room for more plants later" (ADR 0029).
- Colin's long-term goal: a mature garden that waters and feeds itself (KNOWN-GAPS W12). It asks for an ADR before Phase 3. Decisions 4 and 5 are that.

What makes this hard:

**Attention.** An annual in the greenhouse asks for water every 2.5 days. One at a time, twelve of them would ask about five times a day. Twelve plants must not be twelve times the work.

**Plants that affect each other.** Today each plant is worked out alone, from its own last visit to now. That is only possible because nothing else in the garden matters to it. Shade or shared soil ends that: the plants have to be worked out together, hour by hour.

**Time.** From seed to seed takes an annual about four weeks. A line bred over three generations takes about three months.

## Decision 1: how many plants

| Option | For | Against |
| --- | --- | --- |
| A. Three | Little work | Two parents leave room for one seedling, so breeding hardly works |
| **B. Twelve places from the start: eight outdoors and four in the greenhouse (recommended)** | Room for parents and a row of seedlings. One number to explain | Needs care for several plants at once |
| C. Start with three and earn more | Grows with the gardener | A reward for playing, and someone who loses a plant falls further behind |
| D. No limit | Free | No end to the upkeep, and nothing has to be chosen |

With B, one tap waters every plant that is thirsty, and one feeds every plant that is hungry. In the greenhouse that means a visit about every two days, as now. Notices about several plants arrive as one.

## Decision 2: how flowers are pollinated

| Option | For | Against |
| --- | --- | --- |
| A. By hand only | Full control | A garden left alone never makes a cross |
| B. By insects only | Alive without the gardener | Breeding is luck, and nothing happens in the greenhouse |
| **C. Both: by hand anywhere, and by insects between flowers that are open outdoors (recommended)** | A gardener can breed on purpose, and a garden can surprise | Both have to be built |

With C, a flower that nobody pollinates pollinates itself, so every well-kept plant leaves seed. Today's First annual has red and hidden yellow, and single and hidden double flowers. Pollinated by itself, a quarter of its seedlings would be yellow, a quarter double, and one in sixteen both.

## Decision 3: what the page says about a seed you bred

| Option | For | Against |
| --- | --- | --- |
| **A. Its parents, and nothing about how it will look (recommended)** | The first flower is the surprise. Nothing hidden is given away. A guess in the journal gets more interesting | A gardener can't sort seeds before planting them |
| B. A picture, like the packets on the shelf | You know what you plant | Nobody would plant the plain ones. The waiting loses its point |

## Decision 4: how plants affect each other

| Option | For | Against |
| --- | --- | --- |
| A. Only through pollen | Simple. Each plant is still worked out alone, up to the hour of the visit by an insect | No shade, no soil, so no self-sustaining garden |
| B. Everything from the start, with the whole garden worked out together | One change to the engine | The largest and riskiest change comes first, before a garden can even be tried |
| **C. Pollen first. The garden is worked out together only from the part that adds soil and shade (recommended)** | Each part is useful alone, and the hard change comes when there is a garden to test it on | The engine is changed twice |

## Decision 5: how far the self-sustaining garden goes

| Option | For | Against |
| --- | --- | --- |
| A. Not in this phase | Less to build | Colin's goal waits for Phase 4 or later |
| **B. Its first form, outdoors only: soil that keeps food, fallen leaves and dead plants that feed it, shade and leaf litter that slow drying, and seedlings that come up by themselves (recommended)** | With rain, a garden can look after itself through a mild season | Has to be balanced with care, or gardening becomes pointless or a garden collapses |
| C. A full ecosystem, with plants in different roles, pests and helpers | Richest | Fails the one-person test for now |

With B, the gardener stays welcome but not needed: a tended garden flowers more and holds rarer lines, an untended one survives. Seedlings that come up by themselves only take free places.

**Going from B to C later** (Colin's question) mostly adds to B. The large change, working the whole garden out together, is needed for B already. C would add pests and helpers to what the garden remembers, genes for a plant's role in a new catalogue version, and new rules, and the whole balance would have to be simulated again. To keep that door open, part 4 is built so that what a garden remembers has a version number, each influence between plants is a rule of its own, and a new rule counts only from a recorded hour (G21).

## Decision 6: which new plant

| Option | For | Against |
| --- | --- | --- |
| A. None | Nothing to balance | Nothing gives lasting shade, which Decision 5 needs |
| **B. One shrub (recommended)** | First flowers after 2 to 3 months, winter rest, shade, and something that outlives the annuals | Needs its own rates for water and food (W10) |
| C. A shrub and a tree | A tree is the heart of an arboretum | A tree takes 6 to 12 months to flower, so its balance can only be simulated. It also needs a decision about W11 |

The tree would follow once the shrub has proved itself. A shrub is another genus, so it doesn't cross with the annuals. That leaves the question of what a cross between the two would be (ADR 0010) unasked.

## Decision 7: the order

| Option | For | Against |
| --- | --- | --- |
| **A. Four parts, each useful alone: (1) twelve places, care for several plants, the herbarium; (2) pollen, seeds, the family tree and named varieties; (3) the shrub; (4) soil, shade and self-sown seedlings (recommended)** | Small steps. Annuals planted in part 1 can be the parents in part 2 | The self-sustaining garden comes last |
| B. The self-sustaining garden before breeding | Colin's goal sooner | It needs seedlings, and so pollen and seeds, before it can work |

## Small rules to confirm

| # | Rule | Why |
| --- | --- | --- |
| S1 | The plant alive when part 1 comes keeps its spot, its life and its replay unchanged | It is the first one |
| S2 | A plant that reached its seeding stage before part 2 leaves a few seeds in the drawer, as if it had pollinated itself | So the first plant can have offspring even if it dies before breeding is built |
| S3 | A flower gives a few seeds, not dozens, and the gardener picks which to keep | A drawer of hundreds is a chore |
| S4 | Seeds from a mutated branch carry the branch's genes | That is how a lucky branch becomes a line of plants |
| S5 | Seed you bred never spoils, like the seasonal seeds | Same rule for every seed |
| S6 | The herbarium doesn't show how many blank mounts are left | The number alone would say how much is hidden |
| S7 | The family tree shows only what could be seen on each plant | Hidden traits stay hidden |
| S8 | Planting from a shared code (W6) waits for Phase 4 | It needs other gardeners to be worth it |

## One-person test

1B, 2C, 3A, 4C, 5B, 6B and 7A pass, with one condition: **part 4 is simulated over whole years before it is built**, as the care rates were (ADR 0020). Without that its balance can't be judged. No new service or dependency is expected.

## Recommendation

**1B, 2C, 3A, 4C, 5B, 6B, 7A**, with S1 to S8.

## Decision

**Accepted by Colin, 2026-12-26: 1B, 2C, 3A, 4C, 5B, 6B, 7A**, and S1 to S8.

## Consequences

- The Phase 3 spec is written next (`docs/spec/phase-3.md`), with acceptance criteria, and nothing is built before it is approved.
- The settled rule "one living plant at a time" (ADR 0023) ends with part 1, and the table in `ARCHITECTURE.md` is updated then.
- Part 4 changes rules that living plants follow, so G21 in KNOWN-GAPS has to be closed before it: each plant records from when a new rule counts.
- W12 and the rest of W9 are answered, and W10 is settled with the shrub. W11 waits for the tree, and W6 moves to Phase 4.
- The open tries of Phases 1 and 2 (a real phone, the separate PC, a restore, a week of real rain) go on beside it.
