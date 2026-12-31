# 0043. The first tree

Date: 2026-12-31 · Status: **Accepted** by Colin on 2026-12-31, all as recommended: 1A, 2A, 3B, 4A, 5B, 6A with C prepared for another tree, 7A, 8D, 9A, 10A, 11A, 12A, 13 B2 and T1 to T5. The greenhouse is 180 cm high, approved by Colin the same day; 3 m had been a guess (request 0009)

ADR 0039 (Order, step 5) asks for the first tree as a new founder in the genetic language, "to prove that no code is needed for it". This proposes what it is like. It also looks at G29 (flowers on a mutated branch), G30 (mixing hues) and W11 (the rounded life average).

**Does it need new code, a new rule or a migration?** The tree itself doesn't. Three things around it do: growing on after the first flower (13), blossom in spring for a later tree (6.C, asked for by Colin) and a ceiling in the greenhouse (8.D, Colin's idea). The simulated lives below come from the plant core as it is, with catalogue 3 and rules version 4. For the tree alone it takes one founder file and one line on the seed shelf. Every option that needs more says so.

## What it will be like, as recommended

![The recommended tree in summer, in autumn, in its winter rest, and with a mutated branch that bears two flowers, drawn violet here only so that they can be found. The figure is 170 cm tall](images/0043-tree-seasons.png)

| | Winterwake | The tree |
| --- | --- | --- |
| Height | 1.3 m, nine stems | 8 m, one trunk |
| First flower, sown in the greenhouse | day 75 | day 200 |
| Flowers | every 2 months while awake | once each summer in Seattle and Oslo, for about 4 weeks; twice a year where it never rests |
| Open flowers at its best | about 35 | about 120 |
| Lives, in the greenhouse / Seattle / Oslo | 4 / 5.5 / 6.5 years | 10 / 14 / 17 years |
| Water, in the greenhouse | every 6 days | every 6 days |
| Food, in the greenhouse | every 3 weeks | every 4 weeks |

![Simulated lives in five places, with the flowerings and the winter rests](images/0043-tree-lives.png)

| Sown on 15 April | Greenhouse | Seattle | Oslo | Phoenix | Singapore |
| --- | --- | --- | --- | --- | --- |
| First flower, day | 200 | 167 | 170 | 177 | 194 |
| Times in flower | 16 | 13 | 16 | 16 | 16 |
| Lives, years | 9.7 | 14.0 | 17.2 | 9.5 | 9.5 |
| Watered, times a year | 61 | 16 | 8 | 50 | 14 |
| Fed, times a year | 13 | 9 | 7 | 13 | 13 |
| Left alone from its third summer, dies after | 14 days | 19 | 14 | 17 | 49 |

The plants were looked at once a day and got water and food when they needed them. Outdoors the weather was made up from the rough monthly figures that the tests use. With the small natural differences (ADR 0025), twelve plants in each place all died of old age. They were 7.4 to 8.5 m tall and lived 9 to 10 years in the greenhouse and 13 to 14.5 in Seattle.

## Decision 1. What kind of tree

![Four trees drawn from genes by the shared formulas: broad and golden, weeping, an evergreen cone, a palm](images/0043-four-trees.png)

A quick sketch with the shared formulas, not the look: that is the front end's. All four need only genes.

| Option | For | Against |
| --- | --- | --- |
| **A. Broad and golden: a round crown, feathered leaves, yellow flowers (recommended)** | What most people picture as a tree. Shows most of what the language can do: a trunk, a crown, leaves of nine leaflets, autumn and bare twigs. Clearly different from Winterwake | About 300 shoots and 1,100 leaves (at most 372 and 1,349 in 40 plants), so somewhat more to draw than Winterwake's 240 shoots |
| B. Weeping, with white flowers | The most striking outline | "Weeping" is a hidden trait to be found (`FRM`), and would lose its surprise. The most shoots, up to 441. White again, like Winterwake |
| C. An evergreen cone with red flowers | Green in winter, when all else is bare | The most leaves, up to 2,700. A conifer with petals looks odd, and what a plant without flowers means for its life isn't settled (`ORT`) |
| D. A palm | The easiest to draw: one shoot and 12 leaves | All 120 flowers sit on its single tip. It fits a warm place, and a tender one freezes to death in Oslo |

## Decision 2. Its name

It can't be changed once it is loaded. The Latin names belong to 9A, where it is a relative of Winterwake.

| Option | Latin name | For | Against |
| --- | --- | --- | --- |
| **A. Goldenbough (recommended)** | ***Hibernanthus aureus***, the golden winter flower | Fits its flowers and its autumn leaves | A quarter of its own seedlings have white flowers |
| B. Highsummer | *Hibernanthus aestivus*, of the summer | Says when it flowers, and answers "Winterwake" | Not true in the greenhouse. Close to *Horanthus aestivalis*, the Summer ember |
| C. Lanterncrown | *Hibernanthus altus*, the tall one | True of every seedling, whatever its colour | Sounds like Spring lantern, and hanging lanterns are to come as a growth |

With a genus of its own (9B) it would be *Theranthus aureus*, the golden summer flower. A web search found no plant of that name, but there is a real *Thereianthus*, so another might be better. The full name registers were not searched.

## Decision 3. How tall

| Option | For | Against |
| --- | --- | --- |
| A. 4 m | Easy to show beside a 30 cm annual | A large bush. Hardly a landmark |
| **B. 8 m (recommended)** | Six times Winterwake. The tallest of its kind, 9.2 m, can still be guessed at: a guess goes up to 999 cm | Its seedlings can slowly breed past that limit |
| C. 15 m or more | A true giant | **Needs new code:** the limit for guesses, here and on the page. 225 flowers or more. Hard to show beside anything else |

## Decision 4. How long until it first flowers

Colin's target since 2026-12-09 is 6 to 12 months.

| Option | Greenhouse | Seattle, sown in April | For | Against |
| --- | --- | --- | --- | --- |
| **A. About 6½ months (recommended)** | day 200 | day 167, late September | It flowers in its first year, also outdoors, just before its first winter | Outdoors a little under six months |
| B. About 8 months | day 239 | day 212, mid-November | In the middle of the target | In Seattle the cold ends its first flowering after 4 days, and in Oslo it waits until day 429 |
| C. About 12 months | day 355 | day 439, the next June | The greatest event of all | More than a year with leaves only. Until then nobody can breed it |

## Decision 5. How long it lives

| Option | Greenhouse / Seattle / Oslo | For | Against |
| --- | --- | --- | --- |
| A. Shorter | 5 / 7 / 9 years | Its end will be seen, and a place gets free again | Hardly outlives Winterwake |
| **B. In the middle (recommended)** | 10 / 14 / 17 years | An anchor for the garden. Stays within what the saved average can hold (W11, below) | Takes one of twelve places for that long |
| C. The longest the gene allows | 13 / 18 / 23 years | Nearly a companion for life | Passes the limit of W11, so it **may need new code and a migration**. Nobody will see its end for a long time |

**W11.** The average of a life is stored with 6 places, so after many hours awake a small change no longer moves it. After 100,000 hours (11.4 years awake) an average can stop as far as 0.05 from the truth. For a plant that is looked after that is just still harmless: from 0.95 on it has its full size. The recommended tree is awake for 66,000 to 85,000 hours, option C for up to 112,000. **With B, W11 needs nothing.**

## Decision 6. How often it flowers

| Option | For | Against |
| --- | --- | --- |
| **A. Once each summer where there is a winter, twice a year elsewhere (recommended)** | An event to wait for, from late July to the end of August in Seattle. It comes about because it needs three months of leaves after waking | For ten months there is little to see but leaves, autumn and bare twigs |
| B. Two or three times a year | More to see and to breed | That is what Winterwake does |
| C. In spring, on bare twigs, like a cherry | The most beautiful | **Needs a new gene and a new rule:** today the time with leaves only is as long after waking as after seeding, so a plant that flowers right after waking would flower nearly all the time |

**Decided by Colin, 2026-12-31: A for this tree, and C prepared for another one.**

What prepares C, tried in a throwaway copy of the plant core with this tree's genes:

- A new gene, `BDW` (its buds wait through the winter), from 0 to 1. After a winter rest it takes away that share of the time with leaves only. 0 is as today, and every plant there is has 0. It never counts after seeding, so a plant doesn't flower again at once.
- With `BDW` 1, `CYC` 12 and `LFY` 0.88 it flowers as it wakes: once each spring in Oslo, for about 16 days, all 17 times. After about 3 days 91 of its 120 flowers are open and its leaves have a quarter of their size. After a week the leaves are nearly out. So it blossoms on almost bare twigs, and needs no other gene.
- Under glass there is no winter to wait for, so it flowers about every nine months there.
- In Seattle a mild spell can wake it early. The cold then ends the blossom, and it flowers again when spring really comes: 20 times in 14 years. **Proposed: leave that as it is**, as a cherry can be caught by frost too. The other way, only one blossom each year, would leave it without any after a false spring.
- It needs code in the plant core and catalogue version 4, no migration, and nothing new for the front end, which only sees flowers and small leaves. It is best made together with Decision 13, so that there is one new catalogue and not two.

## Decision 7. How it rests in winter

| Option | For | Against |
| --- | --- | --- |
| **A. Like Winterwake: bare, asleep when ten days average below 7 °C, awake again above 10 °C (recommended)** | Autumn colours and bare twigs. In Seattle asleep from November to about April. Frost can't kill it, and nobody has to look after it in winter | Two plants that rest alike |
| B. Asleep, but evergreen | Green in winter. The same life as A | No autumn. There is no evergreen yet, so its drawing hasn't been tried |
| C. Never asleep, but hardy | Always awake | In Oslo frost keeps it under stress for much of the winter: its life average drops to 0.82, against 1.00 |
| D. Never asleep and tender | A tree for the greenhouse and warm places | In Oslo it freezes to death in its first winter, after 8 months |

## Decision 8. Where it may stand

| Option | For | Against |
| --- | --- | --- |
| A. In any place, outdoors or in the greenhouse, as every plant | No rule. A gardener in Oslo can have it in leaf all year | A tree of 8 m under glass, which the front end has to draw somehow. It asks for water every 6 days there, for ten years |
| B. Outdoors only | True to life | **Needs a new rule**, for planting and for moving. And it would have to ask how tall a plant is, because no rule may name a kind |
| C. It takes two places | Its size counts | **Needs new code** and probably a migration |

**Where it is planted never ties it down.** Today every plant can be moved at any time between the greenhouse and outdoors, and keeps its age and its life (F6). If the other place is taken, the two change places.

| Option | For | Against |
| --- | --- | --- |
| **D. A ceiling in the greenhouse, about 3 m (Colin's idea; recommended since 2026-12-31)** | It goes by how tall the plant is now, so it names no kind and gives away no gene. The greenhouse becomes a nursery, and moving the tree out an event. No 8 m tree under glass to draw | A tree can't live under glass for good, so in Oslo it always has its winter. **Needs new code** in the plant core and the API, rules version 5, a small migration for the new notice, and the front end |

Winterwake, at 1.3 m, never meets the ceiling. Its crosses with the tree can. How D works. The table was written for 3 m; the greenhouse has 1.8 m, and what that changes stands at the end:

| | Proposed | Instead |
| --- | --- | --- |
| **The notice** | At 2.5 m: it will soon need to go outdoors. If it is full-grown at its first flower (13 A), the tree reaches 3 m under glass on about day 103, and gets from 2.5 to 3 m in 11 days. With 13 B2 the notice comes on about day 178 and it reaches 3 m at its first flower | Only at 3 m |
| **If nobody moves it** | It gets no taller, and all else goes on. It is never harmed, and grows on once it is outdoors | It suffers, or it moves by itself |
| **If all places outdoors are taken** | It changes places with a plant that fits, or waits at 3 m | It can't be planted without a place kept free |
| **Moving back in** | Refused above 3 m, also when two change places | Allowed, and drawn cut off |
| **Moving out in winter** | Allowed. It goes to sleep, and frost can't kill it | Refused until spring |

It casts no shade until part 4 of Phase 3.

## Decision 9. Whether it can cross with the plants we have

| Option | For | Against |
| --- | --- | --- |
| **A. With Winterwake, in the genus *Hibernanthus* (recommended)** | Needs nothing new. Winterwake has no partner yet, while the annuals have six each. The seedlings can live (below) | Insects carry pollen between the two unasked. Winterwake's pure seed needs a little care |
| B. With nothing: a genus of its own | Its line stays pure. Colin's thought that two woody plants needn't be related | Needs **catalogue version 4**, with one more word for the gene `KIN`. That is a reviewed file and no migration, but it is more than a founder. A second plant without a partner |
| C. With the annuals, as a *Horanthus* | The wildest mixtures | Lives of 4 weeks and 10 years are mixed. Untried, and it undoes what S6 of ADR 0037 kept apart |

**A was tried.** 12 seedlings of the two and 24 of the next generation, in the greenhouse, Seattle and Oslo:

| | First generation | Second generation |
| --- | --- | --- |
| Height | 4.2 to 5 m, five stems | 1.2 to 8.6 m, one to nine stems |
| First flower | day 103 to 149 | day 50 to 451 |
| Lives | 7 to 13 years | 3 to 22 years |

Every one flowered and died of old age. A few of the second generation can be awake for longer than W11 allows for: then their size could be off by a few hundredths.

## Decision 10. When its seed is on the shelf

| Option | First flower in Seattle | For | Against |
| --- | --- | --- | --- |
| **A. The seed always, and a sapling in autumn (recommended)** | Sapling: the next July | Autumn is when trees are planted. Something for the shelf when Winterwake's spring saplings are gone | It soon goes to sleep outdoors. In Oslo it then has only 4 days of flowers in its first year |
| B. The seed always, and a sapling in spring | Sapling: day 139, in early September | Flowers in the same year | The same as Winterwake, in the same weeks. Less than five months to its first flower |
| C. The seed always, no sapling | Seed: day 167 | Simplest | The wait is longest |
| D. The seed in one season only | | Rarer | **Needs new code:** the shelf allows exactly one seed for each season, and those are the four annuals |

A sapling is about 30 days ahead of a seed.

**Decided by Colin, 2026-12-31: A.**

## Decision 11. Flowers on a mutated branch (G29)

The tree shows what G29 expected. A grown mutated branch is 4 m long, has about 32 shoots and bears two flowers, while the whole tree has 120. In the picture above they are the violet dot on the right. By its share of the shoots it would have about 12.

| Option | For | Against |
| --- | --- | --- |
| **A. Two for now, then B as a small step of its own (recommended)** | The tree doesn't wait for it, and the front end can draw it first | Until then a mutation is easy to miss |
| B. One for every 15 flowers of the plant, and at least two | Eight on this tree. Every plant there is keeps its two. All still sit on the branch's own tip, so none moves | **Needs new code in both teams**, and a change to the shared language |
| C. One on each tip of the branch | Looks best | As B, and the server has to work out the branch's shape. Flowers could move while the branch grows |
| D. Two for good | Nothing to do | A large plant hides its rarest surprise |

## Decision 12. Mixing hues (G30)

The plain mean of two hues is wrong only if they are more than 180° apart, such as 350° and 10°.

| Option | For | Against |
| --- | --- | --- |
| **A. The tree has today's green and brown; every later founder keeps its hues within half a circle of its relatives', without passing 0° (recommended)** | Needs nothing. Then the plain mean is always right, because new genes don't mutate yet (P2) | Red-violet leaves beside orange ones have to wait. The rule has to be remembered: a test can check the founder files |
| B. Mix the shorter way round the circle | Right for all hues | **Needs new code** in the plant core. No plant would use it yet |
| C. One hue is dominant, no mixing | Clear colours | **Needs a new catalogue version and new code.** Hues would no longer blend, as agreed in the language |

B has to come before hues can mutate, or with the first plant that needs them, whichever is sooner. G30 stays open until then.

## Decision 13. It is full-grown at its first flower

This came up in the simulation. Every plant reaches its full height with its first full bloom. Winterwake still gets more stems for two years. A tree with one trunk is 8 m tall after eight months and then looks the same for the rest of its life.

| Option | For | Against |
| --- | --- | --- |
| A. Accept it for the first tree, and note it as a gap | Needs nothing. The seasons still change it | Year five looks like year two |
| B1. A gene for how tall it is at its first flower; the rest of its height comes later | A tree that grows for years. With 40% it is 3.2 m at its first flower with some 48 flowers, and 8 m with 120 about 4 years later in the greenhouse, 5 in Seattle and 6½ in Oslo | **Needs new code in the plant core and catalogue version 4.** The young tree has its whole crown squeezed into 3 m, so it looks like a dense ball |
| **B2. As B1, and it also gets new nodes and branches (recommended since 2026-12-31)** | Truest to life: a sapling with few branches that becomes a full crown | As B1, one more gene, and two sentences in the shared language that both teams have to agree on |
| C. Give it a few more stems | It fills out like Winterwake | No longer a tree with one trunk |

![The same tree at its first flower, half-way and full-grown: above only taller, below with new branches too](images/0043-tree-growing.png)

**What B2 would change.**

1. **Two genes**, in catalogue version 4: the share of its height at the first flower (0.4 for this tree) and the share of its nodes (0.6). By default both are 1, so every plant there is grows as now. Two, because nodes that simply followed the height would leave only 3 shoots at 3.2 m. With 0.6 it is 12 of 20 nodes and about 34 shoots, against about 290 full-grown.
2. **New nodes only while it has leaves and no buds.** From the first bud until the last seed the number stands still. Tried on ten trees in 100 small steps each: no shoot vanished or got shorter, but in 780 of 1,000 steps the order of the flowering tips changed. So a node that came during a flowering would move flowers.
3. **The number of flowers follows its height of now**, fixed when the buds form.
4. **The shared language:** `state.nodes` is no longer complete before the first buds, and the tips stay the same because no node comes during a flowering. The formulas that build the plant don't change, as they already take the number of nodes as it is sent. It goes to the front end as request 0008, with a new shared example of a tree at three ages.
5. **Code** in the plant core and the numbers sent in `dna`, **and two columns in the database**, found while planning the code: how far the height and the nodes have come. They can't be worked out from the age, because growth waits during each flowering, and under the ceiling. The ceiling needs the same column and a migration anyway, so it stays one migration.

Earlier drafts said that B2 needs code in both teams. Looking closer, the front end needs none for the shape if it draws from the shared formulas; it has to agree, and to test the new example. That is why B2 is recommended now and no longer B1. A mutated branch on a tree that grows this way is still to be tried.

It has to be decided before this founder is loaded, because a founder can't be changed afterwards.

## Small rules

| | Proposed | Instead |
| --- | --- | --- |
| **T1.** What it hides | White flowers, seen in 1 of 4 of its own seedlings, and both pieces of the weeping form, seen in 1 of 16 | Nothing, or double flowers |
| **T2.** Its own pollen | Accepted, without a hidden copy of the gene that rejects it. Winterwake brings that in | A hidden copy, as Winterwake has |
| **T3.** Its care | As much water as Winterwake, and dead after two weeks alone while awake. The best genes would add one day. A tree that finds its own water needs a rule, and belongs to part 4 (soil) | A new rule now, by height or age |
| **T4.** Its code | `goldenbough-01`, so that no field names a kind of plant (ADR 0039) | `tree-01` |
| **T5.** When it is loaded | Once the front end draws from the genes (request 0005) and it has been looked at there. Until then today's page would draw it as a bush with one stem and call it "a shrub" | At once |

## Its genes

As tried. The genes for shape may still be adjusted when the front end first draws it, before it is loaded. They change nothing about its life, except that `HGT` also sets the number of flowers.

```text
Both strands   PACE=4.00 VIG=0.85 DRT=0.90 NUT=0.20 FLD=S LFC=F GLD=G TRI=0.10 SLF=A
               THK=0.040 WOD=1.00 PHY=A BRP=0.85 BRA=52 BLR=0.62 API=0.35 GRV=0.45
               LFL=55.0 LFW=0.50 LFN=9 LFP=55 LVS=1.00 FLN=0.70 FLZ=14.0 PTN=5
               LCH=99 LCT=99 BKC=27 INT=4.00 BAS=1 CLR=0.30 CYC=16 LFY=0.75 NBD=1.00
               RST=7.0 WKE=3.0 EVG=0.00 HRD=1.00 KIN=Hi FDE=550
Strand 1       MAT=3500 LONG=58500 HGT=780 FLC=Y FRM=N STF=S
Strand 2       MAT=3700 LONG=61500 HGT=820 FLC=W FRM=w STF=f
All others     as in shrub-01, with every hidden trait asleep
```

## What it takes

First the groundwork, if 6.C, 8.D and 13.B2 are chosen: catalogue version 4 with three new genes (`HFF`, `NFF`, `BDW`), the ceiling with its notice and the migration, and requests 0008 and 0009 to the front end. **Rules version 5 isn't needed after all:** the genes' defaults leave every plant as it is, and the ceiling is something the place tells the plant. Then the tree: the founder file, its line in `shelf/seed-shelf.json`, tests of its life like Winterwake's, and new samples in `contract/`. The migration runner loads a new founder without a migration, but it does write to the real database, so that step waits for Colin's go-ahead. The API won't start with the new shelf before the founder is loaded.

Ten years of its life are worked out in 0.2 seconds. One-person test: no new service, dependency, rule or job.

## The groundwork, as built (2026-12-31)

| | What was built |
| --- | --- |
| Genes | `gene-catalogue.v0004.json` is version 3 with `HFF`, `NFF` and `BDW`. They don't mutate yet (P2 of ADR 0039) and aren't sent to the page. A test shows that a Winterwake written under it lives exactly as under version 3 |
| **U1.** How long it grows on | The leafy time of 40% of its grown life, as its stems do. A plant that flowers once has no such time, so for it the genes count for nothing |
| **U2.** What waits | Height and nodes both, from the first bud to the last seed. So the number of flowers, which follows the height, stays the same in a flowering too |
| **U3.** The ceiling | 180 cm, in `rules/garden-rules.json`, with the notice at 150. It may be raised later but not lowered. The environment tells the plant, so the plant core knows of no greenhouse |
| **U4.** Above it already | It stays as tall as it is |
| **U5.** New nodes at the ceiling | **They wait too** (Colin, 2026-12-31). At 1.8 m a tree would otherwise get its whole crown of about 1,100 leaves there, against about 95, and its topmost shoots would come to half a metre above its stem |
| Database | Migration 0025: two columns and the notice kind. Applied to the real database on 2026-12-31, with catalogue version 4 |

**What 180 cm means for the tree.** Sown in the greenhouse it gets the notice on day 119 and stands at the ceiling from day 136, a sapling about 30 days sooner. Its first flower comes on day 200, so it flowers at its real size of 3.2 m only outdoors. One that is left inside flowers all the same, at 1.8 m with 48 flowers, and lives as long. Winterwake and the annuals never reach 150 cm. A tall seedling of Winterwake can get to 155 cm, and then gets the notice without need.

The front end has agreed to requests 0008 and 0009. The shared examples now hold the tree at three ages.

**The founder** is written (`founders/next/goldenbough-01.json`), with tests of its life and samples (`contract/samples/tree.ts`). It waits in that folder, which nothing loads, because of T5: a founder in `founders/` would go into the database with the next migration, and the genes of its shape can still be adjusted until then.
