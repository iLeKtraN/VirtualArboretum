# 0039. One genetic language for all flora

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-30 as recommended (1C, 2A, 3A, 4A, 5A, 6A, P1 to P8). Both teams agreed on the formulas on 2026-12-31 (`contract/plant-language.md`), and the plant core is built (Order 2, see "As built") · Amends ADR 0002 (lifespans by growth form), ADR 0010 Decision 2 (the `GF` gene), ADR 0023 and 0024 (what the page is sent) and ADR 0037 (Winterwake's genes, S6)

## Context

**Direction (Colin, 2026-12-30):** drop the distinction between plant, shrub and tree. One genetic language should describe any flora, and the page should be given the DNA to draw each plant from it, the same way every time, without knowing what kind it is. "A tree can mean any number of plant types" with no relation to each other. Earlier decisions about DNA may be rewritten. Both teams know the formulas, and change them only together, so that neither expects a value that isn't there.

**Today** one gene, `GF` (annual, shrub, tree), decides seven unrelated things at once:

| What `GF` decides now | Where |
| --- | --- |
| How long each stage of life takes | rules `stage_shares` |
| Whether it flowers once or again and again | rules `perennial` |
| Whether it rests in winter and drops its leaves | rules `rest` |
| Whether frost can kill it | `frost_stress_limit` |
| How fast it drinks, eats and suffers | `drying_factor`, nutrient use, `stress_rise_factor` |
| Whether it is drawn with one green stem or many woody ones | `looks.bush` |
| Which plants it can be crossed with | `CanCrossWith`, S6 |

So a plant with a soft stem that lives for years, or a woody one that flowers once and dies, can't be written down. A tree would need a third set of all seven.

**Can it be done?** A trial says yes. These ten were drawn from 17 genes and their colours each by one set of formulas. Nothing in the code asks what kind of plant it is, and each comes out the same in every run (`contract/plant-language-trial.mjs`):

![Ten plants of very different kinds, drawn by one set of formulas](images/0039-ten-plants-one-language.png)

It is a rough sketch, not the look: that is the front end's.

## Decision 1. What describes a plant

| Option | For | Against |
| --- | --- | --- |
| A. Keep `GF` and add trees | Nothing to undo | What Colin wants to be rid of. Every new kind of plant needs a new form and new rules |
| B. A "habit profile" for each kind (the front end's Addendum A) | Quick to tune one plant | The same distinction under another name: a profile outside the genome can't be inherited or mixed |
| **C. Genes only (recommended)** | Each property varies, is inherited and mixes by itself. A new kind of plant is a new founder, not new code | 28 new genes, 19 of them for the drawing. Winterwake's genome and part of its rules are written again |

With C, each property has its own gene: how woody, how many flowerings, whether it rests, how hardy, how many stems, how it branches, what its leaves are like. The list with units and ranges is in `contract/plant-language.md`. **No gene, rule, formula or field may name a kind of plant.** "Shrub" and "tree" stay words that the page may use in a sentence.

## Decision 2. What the page is given

| Option | For | Against |
| --- | --- | --- |
| **A. The genes that show, by name and value (recommended)** | Enough to draw the plant exactly. Surprises stay surprises (ADR 0009). Every key is always there; `null` means "not seen yet" | The page can't work out what a plant will become. It shouldn't |
| B. The whole genome, both strands | Complete | Silent traits and hidden colours can be read in the browser, which ends the surprise of breeding. The page would have to repeat dominance and blending |
| C. Finished shapes, worked out by the server (Addendum A7) | One place works everything out | Large answers for big plants, and the server decides how plants look, which is now the front end's |

Genes about a plant's future (final height, age at flowering, lifespan) aren't sent either: the gardener guesses at those (ADR 0028). Their effect arrives as today's state: height, number of nodes, number of stems.

## Decision 3. How both teams share the formulas

| Option | For | Against |
| --- | --- | --- |
| **A. One written text, with worked examples that both sides' tests must reproduce (recommended)** | Either side can read and check it. No shared code to keep running in two languages | A formula both sides need is written twice, and the examples keep the two the same |
| B. One shared library | Can't differ | C# and TypeScript would have to run the same code: a new tool chain for one person |
| C. Only the front end has them | Least work | What Colin wants to avoid: one side changes, the other finds out later |

The text gets a version number. Each plant is sent with the version it is written in, and a version has a fixed list of values. A change is a request in `contract/requests/` that both teams answer and Colin merges. The back end goes on sending the old version until the page reads the new one.

## Decision 4. Flowering once, or again and again

ADR 0010 refused to work out the growth form from the lifespan, because a small mutation could turn an annual into a shrub. That danger stays in mind here.

| Option | For | Against |
| --- | --- | --- |
| **A. A gene for how many flowerings its life holds (recommended)** | One rule for all: a life is divided into that many cycles. 1 is an annual, 22 is Winterwake. A mutation changes 22 to 21, and is too small to take 1 to 2 at once | A cross could give a plant of 2 or 3 flowerings, which nobody has tried yet |
| B. A gene with two forms, once and again | Closest to today | A switch between two kinds of plant, again |

## Decision 5. Which plants can be crossed

| Option | For | Against |
| --- | --- | --- |
| **A. A gene for the pollen group (recommended)** | Says exactly what it does. Two woody plants needn't be related, and a woody and a soft one can be. It never mutates | One gene that nobody sees |
| B. Everything crosses with everything | Any mix is possible | Undoes S6, that genera don't cross; many crosses would hardly be able to live |
| C. By how alike their genes are | Nothing to assign | Hard to predict for a gardener and hard to explain |

## Decision 6. The plants there are

The living plant and the seven annuals must live exactly as before. Winterwake isn't in the real database yet, because migration 0021 is waiting.

| Option | For | Against |
| --- | --- | --- |
| **A. Write Winterwake anew before it is loaded; read old genomes with default values (recommended)** | No shrub is ever stored under the old gene. An old genome isn't touched: each new gene has a value that means "as the annuals always were" | Migration 0021 waits longer. Until then the real program stays at the version before PR 50, because the newer one doesn't start without 0021 |
| B. Load 0021 now, change it afterwards | Winterwake can be planted soon | A founder can't be changed once loaded. A shrub planted now would have to be carried over, or live by the old rules for good |

`core-rules.v0001` to `v0003` and catalogues 1 and 2 stay as they are. Catalogue 3 was never loaded, so it is replaced. A test already keeps that the annuals live the same.

## What becomes of Addendum A

Its reference calculations are right: all four draws, both outcomes and the rounded sizes were reproduced. Most of it is kept.

| Addendum A | Here |
| --- | --- |
| Draws from SHA-256 of a named part, so nothing depends on order | **Kept**, with the plant's id in place of a private key, since the page has to draw them too |
| A shoot of nodes, side shoots at nodes, tapering, the bend towards or away from up, the angles around the stem | **Kept** |
| Habit profiles for annual and shrub | **Dropped** (Decision 1). Spacing, angle and thickness are genes of their own |
| Departure angle as an offset to a profile (which the review also chose) | **The angle itself.** Without profiles there is nothing to offset from |
| Leader strength as a chance for each bud | **How much shorter the upper branches are.** It gives the cone of a conifer and the round head of a broad tree, and doesn't change when something is cut |
| The server decides each bud day by day and keeps it | **Not needed for the look.** The same number for the same bud every time gives the same plant. Size and number of parts already follow care |
| Growth by a fixed step for each day of the plant's life | **From the height and nodes of today.** With the addendum's step the example is full-grown in about 8 of the plant's days, while the annuals take 52 to 96 to their first flower |
| Towards the light; replacing a cut shoot | **Later.** The server doesn't know where light comes from, and only a mutated branch can be cut |

## Small rules

| | Proposed | Instead |
| --- | --- | --- |
| **P1.** Food | Used by the day of the **world**, less by woody plants. The annuals and Winterwake eat as now, and a fast-living tree no longer starves (closes W10) | By the day of the plant's life, with a rate for each kind |
| **P2.** New genes in seeds | They blend, but **don't mutate** until the drawing is in use | They mutate from the start |
| **P3.** Height | The gene may say anything from **2 cm to 40 m**, against 20 to 150 cm now. It is a limit on what can be written, not a size any plant gets: today's plants keep theirs. A mutation changes height by a share of itself instead of by about 6.5 cm, which is a third of a moss-sized plant and nothing to a tree. The server sends true centimetres, and how a plant of 15 m stands beside one of 30 cm is the front end's question | Keep 20 to 150 cm: trees no taller than Winterwake, or drawn larger than they are |
| **P4.** The Journal's drawings | Go on reading `looks` as now, `bush` included, until the front end moves them over | Moved over at once |
| **P5.** The seven annuals | All read the **same default body**, so in the new drawing they differ in height, colour, petals and leaf form as today. New editions of them with bodies of their own can come later as new founders | Write new genomes for all seven now |

Colin asked on 2026-12-30 that the plan leave room for fantasy features later: gradients, bark skins, translucent leaves, caps, lanterns, tendrils, hanging strings, bristles, thorns, swollen and twisted trunks, blossoms on a trunk. As properties of a leaf or a shoot most of them are simply more genes. Three things are cheaper to settle in version 1 than to change later:

| | Proposed | Instead |
| --- | --- | --- |
| **P6.** Places for growths | Version 1 names **five places** that can bear something: the tip of a shoot, a node, along the bark, under a branch, and the foot. Each has a gene for what grows there, which today is only a flower at a tip or nothing. A new growth is then a new word in a list | Flowers at tips only. Every growth later changes the structure and the formulas |
| **P7.** Colours and outline | Genes for the **colour of leaves and of bark**, which the draft lacked, and for how a shoot's thickness runs from foot to tip, which was a fixed taper | The page picks the colours of leaves and bark. A bottle trunk needs a new formula |
| **P8.** Rarity | Sleeping traits share one chance, so each new one makes the others rarer. Fifteen more would make today's nearly four times as rare. **Add them in small groups, and settle the chance again with each** | Keep the shared chance and let all grow rarer |

## What the language can't say

How fungi, algae and mosses live, though with P6 a stalk with a cap can be drawn; climbing on a support; roots; the shape of a flower beyond its size, number of petals and place. Each can be a later version. "Any flora" means that new genes are added to one language, never that a kind of plant gets its own.

## What it costs

The shrub's life in the plant core is reworked: the rules file, `LifePlan`, `PlantWalk`, `Portrait`, `CanCrossWith` and their tests. The rest of PR 50 (shelf, sapling, winter notices, journal) stays. Winterwake's numbers have to be measured again in the four trial places. It is more genes to balance, but one set of rules instead of one for each kind, so it passes the one-person test better than a third growth form would.

## Order

1. The environment block for the page, as agreed in the review. It doesn't depend on this.
2. The plant core: catalogue 3 and a new rules version, with Winterwake written anew. The annuals' test must stay the same.
3. The genes that show in the API, with samples and worked examples in the contract. Then migration 0021, with Colin's go-ahead.
4. The front end draws from them.
5. The first tree, as a new founder, to prove that no code is needed for it.

## As built in the plant core (2026-12-31)

`rules/core-rules.v0004.json` has one set of numbers for all plants, and `catalogue/gene-catalogue.v0003.json` is written anew: `GF` is gone and 41 genes are new, each with the value that old genomes are read with. Winterwake is written in them. The older rules files still work, for plants that were planted by them.

**The annuals live exactly as before.** 84 lives of the seven annuals, indoors and outdoors, are the same to the last digit under rules versions 2, 3 and 4, also when a plant is sown under one and lives on under another. A test keeps it so.

**Winterwake measured again** (sown in April; in brackets, before):

| | Greenhouse | Seattle | Oslo | Phoenix | Singapore |
| --- | --- | --- | --- | --- | --- |
| First flower, day | 75 (75) | 63 (63) | 73 (73) | 64 (64) | 71 (71) |
| Times in flower | 22 (23) | 22 (22) | 24 (24 to 25) | 22 (23) | 22 (23) |
| Lived, years | 4.0 (4.0) | 5.5 (5.5 to 5.9) | 6.5 (6.5 to 6.9) | 4.0 (4.0) | 3.9 (3.9) |
| Watered | every 6 days | 19 times a year | 10 times a year | every week | every 3 weeks |

It now flowers as often as its gene `CYC` says. In Oslo it gets two more, because cold cuts some flowerings short.

Small rules that came up while building it. Colin accepted K2, K4 and K5 as built on 2026-12-31, and made K1 and K3 genes:

| | Built | Instead |
| --- | --- | --- |
| **K1.** How fast flowers fade | A gene, `FDE`: the biological days in which all open heads fade, 5 to 1,000. The annuals have 25 and Winterwake 285, both as before. New heads after a cut come twice as fast | One rule for all plants |
| **K2.** Hardiness `HRD` | Frost can kill up to 0.5. Above that it only weakens, and the less the hardier | Only a plant with exactly 1 is safe, as the table in the language reads at first sight |
| **K3.** Waking | A gene, `WKE`: how many °C warmer than `RST` it has to be, 0.5 to 12. Winterwake has 3: asleep below 7, awake above 10, as before | 3 °C for every plant |
| **K4.** Today's colours as hues | Leaves 99°, bark 27°, read off the Journal's drawing. The front end can still name others | |
| **K5.** What `looks.bush` is sent for | A plant that is at least half woody, has several stems or rests. Until the front end draws from the genes (P4) | |

## As built in the API (2026-12-31)

- `dna` goes with every plant of the garden: `language`, `genes`, `state` and `branch`, as section 1 of `contract/plant-language.md` says. Replays, the herbarium, the family tree and seed packets have `looks` only, until the front end asks for more.
- A hidden trait that wasn't seen yet is `null`, and so is all that belongs to it. A trait that needs several genes has one key of its own, because a single piece would tell what is hidden.
- Hidden traits with nothing to draw are left out (`RES`, `RBL`, `WRN` and `ANT`): once found they are in the plant's `discoveries`.
- The flower genes of a bred plant are `null` until its first bud. After that they aren't held back again, in `looks` neither.
- The 19 shared examples are a test in the plant core too, with the language's formulas written down once more for that test alone. The server doesn't draw.
