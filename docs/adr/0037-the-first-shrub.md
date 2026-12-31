# 0037. The first shrub

Date: 2026-12-26 · Status: **Accepted** by Colin 2026-12-26 (1B, 2A, 3B, 4A, 5A, 6B, 7A, 8A, 9C, S1 to S11, with S6 changed and S2 as A). Step 1, its life (L1 to L4), and step 2, its drawing (V1 to V4), were accepted the same day with Colin's merge of PR 47 and PR 49. Step 3, the rest (N1 to N8), was accepted 2026-12-30 with Colin's go-ahead to merge PR 50. Migration 0021 is not applied to the real database yet

Phase 3, part 3 (`docs/spec/phase-3.md`, F30 to F35) asks for one shrub that is always on the seed shelf, flowers after 2 to 3 months, lives for years, rests in winter outdoors, asks for less than an annual and doesn't cross with the annuals. This proposes its genes, numbers, looks and name. It answers W9 and the shrub half of W10. A founder can never be changed once it is in the database (ADR 0014), so nothing is loaded before its numbers are measured with the real engine.

Settled and not reopened: the growth form gene and the cycle of stages (ADR 0010), a faster pace gene for longer lives (ADR 0002), one shrub before any tree (ADR 0034).

## What it will be like

| | First annual | The shrub |
| --- | --- | --- |
| First flower, in the greenhouse | day 16 | about day 75 |
| Flowers for | about 6 days, once | about 3 weeks, again every 8 weeks while it is awake |
| Lives | 4 weeks | about 4 years where it never rests, 6 in Seattle, 7 in Oslo |
| Water every | 2.6 days | about 6 days |
| Food every | 9 days | about 4 weeks |
| Left alone while awake, it dies after | 7 days | about 2 weeks |
| Left alone in its winter rest | (dies of frost) | loses nothing |

Outdoors, worked out from rough monthly figures for each place, with a season by the usual climate (the days awake are from Decision 3). The engine isn't built for shrubs yet, so these come from a small calculation and will be measured again before the shrub is loaded:

| | Seattle | Oslo | Phoenix | Singapore |
| --- | --- | --- | --- | --- |
| Awake in a usual year | 19 April to 14 November | 21 May to 11 October | All year, or nearly | All year |
| First flower, sown in mid-April | after 60 days | 72 | 65 | 75 |
| First flower, sown in mid-October | after 229 days | 254 | 88 | 75 |
| Times in flower a year | 4 | 3 to 4 | 6 | 6 |
| Lives | 6 years | 7 years | 4 years | 4 years |

## Decision 1. How often it flowers

| Option | For | Against |
| --- | --- | --- |
| A. Once a year, in spring | As most real shrubs do | A generation of shrubs takes a year, and for 11 months there is little to see |
| **B. Again and again while it is awake: about 3 weeks of flowers, then pods, then leaves only (recommended)** | Something happens every month or two, and shrubs can be bred. Some real roses do this | Less of an event each time |
| C. All the time, once it has started | Most to see | Nothing to look forward to, and hardly true to life |

With B its flowers drop when it goes to sleep, and pods that have formed are ripe. After waking it needs about 4 weeks to flower again.

## Decision 2. How long it lives

| Option | For | Against |
| --- | --- | --- |
| **A. About 4 years of being awake, so 6 or 7 calendar years where there is a winter (recommended)** | Outlives dozens of annuals, and still has an end, as every plant here has. Its seeds carry it on | A loved plant does die one day |
| B. About 8 years of being awake | A companion for longer | Hard to balance: nobody will see its end for a decade |
| C. It never dies of old age | Never lost, if it is looked after | The only plant without an end. One place is taken for good unless it is taken out |

## Decision 3. When it goes to sleep and wakes

| Option | For | Against |
| --- | --- | --- |
| A. By the climate of its place: the same growing season by which seeds sprout, when the usual temperature is 10 °C or more (was recommended) | The page can tell the date long before. Already built for seeds | A warm November doesn't keep it awake |
| **B. By the weather: after a run of cold days, and again after a run of warm ones (Colin)** | Closer to nature, and every year is different. Frost can't kill it (4A), so waking too early costs it something but never its life | No date can be told, only a usual one |

**How B works.** It falls asleep when the last ten days were colder than 7 °C on average, and wakes when they were warmer than 10 °C. The gap between the two keeps it from going to and fro. Tried with the daily temperatures of 2011 to 2025 from NASA POWER, for the middle of each city:

| | Wakes, earliest to latest | Usually | Falls asleep, earliest to latest | Usually | Days with frost while awake |
| --- | --- | --- | --- | --- | --- |
| Seattle | 15 March to 21 May | 19 April | 31 October to 28 November | 14 November | 1 a year |
| London | 22 March to 16 May | 19 April | 4 November to 4 December | 23 November | 1 a year |
| New York | 23 March to 5 May | 22 April | 16 November to 11 December | 29 November | 1 a year |
| Oslo | 28 April to 11 June | 21 May | 27 September to 18 October | 11 October | 2 a year |
| Tokyo | 21 February to 8 April | 23 March | 11 to 27 December | 17 December | 1 in 3 years |
| Phoenix | January or early February | | January or February | | 4 a year |

In Phoenix it rests for a few weeks in about every second winter. Ten days with these two numbers gave one rest a year nearly everywhere; seven days let a warm week in winter wake it more often. The page shows the usual dates of the place, said as usual ones. Seeds still sprout by the climate.

## Decision 4. Frost while it is awake

In spring and autumn a cold night can come while it has its leaves.

| Option | For | Against |
| --- | --- | --- |
| **A. It hurts, but frost alone never kills it (recommended)** | A cold night matters, and a plant of several years isn't lost in one | Softer than for the annuals |
| B. As for the annuals: a day of frost can kill | One rule for all | Years of care gone overnight |
| C. It does nothing | Simplest | The frost warning would mean nothing for it |

## Decision 5. How much care it asks for while awake

| Option | For | Against |
| --- | --- | --- |
| **A. Water every 6 days or so, food every 4 weeks or so, two weeks without care before it dies (recommended)** | Less than an annual, as F31 asks. A week away is no trouble. In rain it hardly needs the gardener | Somewhat less to do |
| B. As much as an annual | No new numbers for water | Years of watering every second day |
| C. Hardly any: water every 2 weeks, food every 3 months | Nearly looks after itself | Little is left for part 4, where a garden learns to do that |

## Decision 6. Its own pollen (W9)

| Option | For | Against |
| --- | --- | --- |
| A. It always accepts it | One shrub gives seeds by itself | Never different from the annuals |
| **B. It accepts it, but carries one hidden copy of the gene that rejects it (recommended)** | The first shrub gives seeds by itself. With its own pollen about 1 in 4 of its offspring will need a partner, which is there to be discovered | Only seen in the second generation, after some months |
| C. It always rejects it | As many real shrubs do. A reason to plant two | A gardener with one shrub gets no seed for months, and two take two of the twelve places. All its offspring reject too, so a variety has to come from pairs |

## Decision 7. How it looks

![Two forms, in flower, in autumn and in winter rest. A quick sketch with the page's own leaves and flowers](images/0037-shrub-forms.png)

| Option | For | Against |
| --- | --- | --- |
| **A. A bush: several woody stems from the ground, fuller each year (recommended)** | Looks like a shrub at once, and leaves the single trunk for the first tree | The most new drawing code |
| B. A small tree on one trunk | Neat, and easy to tell from the annuals | A later tree would look the same |
| C. The annual's drawing, larger | Least work | Doesn't look like a shrub, and bare in winter it is a stick |

In A and B its leaves turn red and gold in the last two weeks before its rest, then fall. Bare twigs carry small buds.

## Decision 8. Its genes

A year has more biological days than an annual ever uses. The gene for the time to first flower goes up to 120 days, and a shrub needs about 1,080 (three years).

| Option | For | Against |
| --- | --- | --- |
| **A. A third version of the gene catalogue with wider ranges for time to flower and length of life, and a pace of about 3.2 (recommended)** | What ADR 0002 and 0010 planned. Its numbers mean what they say: three years to its first flower, lived about three times as fast as an annual. Trees can use it | Another catalogue version. Living plants keep theirs, and new seeds are written under the new one |
| B. Keep the ranges, and give it a pace below 1 | No new catalogue | The gene would say that it flowers after 100 days and lives slower than an annual, the opposite of what was decided |
| C. Keep the genes, and stretch the stages in the rules | No new catalogue | Two shrubs could hardly differ in time to flower, and the real numbers are hidden in a rule |

Other genes, with A: single white flowers with hidden double ones, flat leaves with hidden cupped ones (was: hidden red flowers, see L1), no glands, few hairs, about 130 cm tall, good against drought, no hidden trait awake or primed. Colours, petals, leaves and all hidden traits use the same genes as in the annuals, so nothing new has to be drawn for them.

## Decision 9. Its name

It needs a genus of its own, because it doesn't cross with *Horanthus*.

| Option | Latin name | Meaning |
| --- | --- | --- |
| A. Slumberbush (was recommended) | ***Hypnanthus frutescens*** | Sleeping flower, growing into a shrub (Greek *hypnos*, sleep) |
| B. White thicket | *Thamnanthus albus* | White shrub flower (Greek *thamnos*, shrub) |
| **C. Winterwake (Colin)** | ***Hibernanthus candidus*** | Shining white winter flower |

A web search on 2026-12-26 found no plant or animal by any of the three genus names. The full name registers were not searched one by one. As with the annuals, the name can't be changed once it is loaded.

## Small rules

- **S1.** In the greenhouse it never sleeps and flowers all year round. *Instead:* a cool greenhouse with a winter.
- **S2.** (Changed after a question from Colin.) Asleep, it uses no food, dryness doesn't hurt it and its stress fades. Its soil has its own weather meanwhile: rain wets it and dry days dry it, so it wakes in the soil that the winter left. See below. *First proposal:* it always wakes with moist soil.
- **S3.** Hours asleep don't count towards how well it has been looked after, as with seeds that rest. *Instead:* count them as good care.
- **S4.** Moved indoors while asleep, it wakes. Moved outdoors in winter, it goes to sleep. *Instead:* it can't be moved while asleep.
- **S5.** There is a notice when it goes to sleep and when it wakes. *Instead:* only in the journal.
- **S6.** (Colin) Pollen between a shrub and an annual can be tried and never gives a pod. The page and both journals then say that the two aren't closely enough related. The page doesn't say so before, but the Latin names give it away: only plants of one genus can cross. Insects carry pollen only between plants that can cross, because a visit that comes to nothing would never be seen. *First proposal:* it isn't offered at all.
- **S7.** A mutated branch stays for all its years, until it is cut. *Instead:* it is gone after the winter.
- **S8.** The sapling is on the shelf for the whole spring, is planted straight from there, and starts with its leaves: about 2 weeks ahead. *Instead:* only two weeks a year (the starting value of ADR 0018), or kept in the drawer.
- **S9.** A shrub isn't asked to be guessed about how many days it will live, only its first flower and its height. *Instead:* all three, and years to wait for one.
- **S10.** Removing spent flowers lengthens the flowering it is in, as with annuals. *Instead:* it brings the next one sooner.
- **S11.** Its journal has a heading for each year. A replay takes as long as an annual's and passes quickly over the winters. *Instead:* leave the winters out.

## Soil moisture (Colin's question about S2)

Colin asked whether soil moisture shouldn't be independent of the plant, as part of a record of the environment. Today a plant's water meter is the moisture of the soil it stands in (ADR 0008 and 0019). Rain and drying come from the environment, but the moisture is kept with the plant, begins with it and goes with it.

| Option | For | Against |
| --- | --- | --- |
| **A. Now: the soil of a sleeping shrub follows the weather (S2). In part 4: each place outdoors keeps its own moisture, beside the food that F36 gives it (recommended)** | The shrub wakes in believable soil. Part 4 already gives each place a soil that remembers, works the plants out together and settles how past lives stay as they were (F42, G21) | Until part 4, a new plant still starts with moist soil, wherever it is put |
| B. Each place keeps its own moisture now, before the shrub | Right from the start | Much of part 4 has to be built first, the first plant's past needs G21, and the shrub waits |
| C. Leave it with the plant for good | No work | Soil can't stay wet or dry between plants, and neighbours can never share water |

Colin chose **A** (2026-12-26). In both A and B a gardener who is away for a winter loses nothing by it: dry soil starts to matter only once the shrub is awake, and then it has about two weeks.

## What it takes

- `rules/core-rules.v0003.json`, with a growth form of its own for the shrub: stages that repeat, rates for water, food and stress, and its rest. The annuals' numbers stay as they are, and a test proves that their lives do (G21 stays open).
- `catalogue/gene-catalogue.v0003.json` and `founders/shrub-01.json`, both loaded with a migration.
- Migration 0021: whether a plant started as a seed or as a sapling. The saved state of a plant needs no new format: it has a place for rest and for the number of flowerings since ADR 0010 and 0015.
- The environment port gets one more value, the average temperature of the last ten days, because a rule now reads it (ADR 0019). Weather of the ten days before a plant came outdoors is needed for it, and is kept like the rest.
- What can cross is decided by the growth form gene for now, as all annuals are one genus. A second genus of shrubs would need a gene for it.
- One-person test: no new service, dependency or job.

## Step 1 as built: its life (2026-12-26)

Measured with the real engine, planted on 15 April and 15 October, looked at once a day and given water and food when it needed them. Outdoors the weather was made up from the rough monthly figures that the tests use:

| | Greenhouse | Seattle | Oslo | Phoenix | Singapore |
| --- | --- | --- | --- | --- | --- |
| First flower, sown in April / October | day 75 / 75 | 63 / 205 | 73 / 258 | 64 / 87 | 71 / 75 |
| Times in flower in its life | 23 | 22 | 24 to 25 | 23 | 23 |
| Lived | 4.0 years | 5.5 to 5.9 | 6.5 to 6.9 | 4.0 | 3.9 |
| Watered by the gardener | every 6 days | about 18 times a year | about 10 times a year | every week | every 3 weeks |

It is fed about every 3 weeks while awake: a full plant lasts 4 weeks, but one feed fills only part of it. Left alone while awake it dies after about 15 days. Two years are worked out in under 0.1 second. Whole lives of all seven annuals, in the greenhouse and outdoors, are the same to the last digit as before the change and under rules version 3; a test keeps it so.

Small rules that came up while building it:

| | Built (recommended) | Instead |
| --- | --- | --- |
| **L1.** Red can't hide behind white | White is the weakest colour gene, so a white plant has two white copies. It hides **cupped leaves** and double flowers, each seen in about 1 in 4 of its own seedlings. For: something to discover, already drawn. Against: cupped leaves are one of the three parts of sticky traps, though the other two stay very rare | **Hide only double flowers.** For: simpler. Against: less to discover. *Or* a white gene that hides red: every annual would need it too |
| **L2.** Small changes of the time to first flower and the length of life | **A share of the value** (about 3%), so a shrub's time to first flower changes by some 30 biological days, 2 real ones. Annuals breed exactly as before | **The same 3.5 days for all.** For: one number. Against: nobody could ever breed a quicker shrub |
| **L3.** Sleep before its first flower | It **goes on where it stopped**, so a young plant can flower soon after waking. For: no winter sets it back. Against: buds can come before a full set of leaves | **Four weeks of leaves first**, as after later winters. For: one rule. Against: a young shrub in Oslo waits longer |
| **L4.** Soil while it sleeps | Dries **half as fast**, because there are no leaves to drink. For: F32 says it hardly drinks. Against: one more number | **As fast as awake.** For: simpler. Against: it nearly always wakes thirsty in dry places |

Its numbers are in `rules/core-rules.v0003.json`, which is in force once the API is rebuilt and changes nothing for the annuals. Until step 3 the gene catalogue and the founder waited in `catalogue/drafts/` and `founders/drafts/`, where neither the API nor the migration runner looks, because the API won't start with a catalogue that the database lacks and a founder can't be changed once it is loaded. Step 3 moves them out and loads them.

The saved state keeps its format. For a plant that flowers again and again, `rebloom_offset_s` also holds the time from its first flowering to this one, and `cycle` counts a flowering that the cold cut short.

Left for step 3, when the first shrub can be in a database: reading and keeping the weather of the ten days before a plant came outdoors, how pods ripen when the plant goes back to leaves, and the wording for winter in notices, on the page and in the journal.

## Step 2 as built: its drawing (2026-12-26)

![The shrub as it is drawn: a month old, in bloom, with pods, in its third year, leaves turning, late autumn, asleep, and in spring](images/0037-shrub-drawn.png)

A bush of up to nine stems, each with its own place, so that a new stem never moves the others. Leaves turn one by one, some red and some gold, and leave a winter bud behind where they drop. It has a pressed drawing, night colours and a description in words ("A shrub about 130 cm tall, six woody stems, leaves turning red and gold"). The annuals are drawn exactly as before (every sample compared as text). On a computer slowed down four times it still moves at about 60 pictures a second.

Small rules that came up while building it:

| | Built (recommended) | Instead |
| --- | --- | --- |
| **V1.** When the leaves turn | They follow the **forecast** of the cold that will send it to sleep, up to 14 days ahead. For: the colours come before the rest, as Decision 7 says. Against: if the cold doesn't come, leaves can turn green again | **Only once the ten days are cool**, a little above the limit for sleep. For: never goes back while it gets colder. Against: a sudden cold gives no autumn, and a cool summer looks like one |
| **V2.** New leaves in spring | Out in **12 real days** after waking. For: slow enough to watch. Against: it stands nearly bare for a few days while it is already awake and thirsty | **At once.** For: simpler. Against: spring is over in one visit |
| **V3.** How it fills out | One stem as a seedling, **five at its first flower, nine from about its third year**. For: each year looks fuller. Against: no change after that | **Go on to the end of its life.** For: always something new. Against: slow to notice, and a very dense, heavier drawing |
| **V4.** Flowers on an older bush | **More stems bear more flowers**, up to about 36. For: an old bush is worth keeping. Against: more to deadhead, though pruning takes them all at once | **As many every year.** For: simpler. Against: a full bush looks sparse in flower |

The saved state has one more moment, when the plant last woke. It gets its column in migration 0021, with step 3.

## Step 3 as built: the shelf, the sapling, winter and the journal (2026-12-26)

Migration `0021_shrub.sql`, with gene catalogue version 3 and the founder `shrub-01`. No value in an existing row changes: tried on a database of 86 plants made by the version before it, where every old value stayed the same and every life replayed to the same end.

- **The shelf** always has Winterwake. From March to May, or September to November in the southern half of the world, the same card also has a sapling. Neither goes into the drawer.
- **Other genera.** Pollen of an annual can be put on a shrub and the other way round. It uses up the visit and gives no pod, and the page and both journals then say why. The page doesn't warn beforehand. Insects fly only between plants that can cross.
- **Winter.** The page says when a shrub usually falls asleep and wakes at its place, and that the weather decides. While it sleeps the page says so, and shows no needs. There are notices for falling asleep, waking and the end of each flowering.
- **Looking back.** A journal that spans more than one year has a heading for each. The guess about how long a plant lives isn't asked for a shrub (S9).
- **Weather before planting.** The eleven days before a plant came outdoors are now asked for and kept, because its rest depends on the ten before each hour.

Tried with the whole program and a clock that was moved on day by day, with a sapling planted outdoors in Seattle on 25 April and made-up weather: it was still too cold, so it slept until 9 May. It flowered in July, August and October, slept from 18 November to 23 April, and stood 128 cm tall with 20 pods by the next July. In its second winter it slept from 9 November, woke for a week in a warm December and slept again from 25 December: the weather decides. A sapling planted in a cold spring rests first, as a seed does.

Small rules that came up while building it:

| | Built (recommended) | Instead |
| --- | --- | --- |
| **N1.** How far ahead a sapling is | It starts **where a seedling's stage ends**, about 12 days ahead. For: one clear point in its life, with its first leaves. Against: a little less than the two to three weeks once spoken of | **Exactly 18 days ahead.** For: more of a head start. Against: a made-up point in the middle of a stage |
| **N2.** How many saplings | **As many as there are free places**, all spring. For: nothing to keep count of. Against: a sapling isn't special | **One each spring.** For: a small yearly event. Against: a dead sapling means a year's wait, or starting from seed |
| **N3.** Pods | **Up to four in each flowering**, so about twelve a year. For: every flowering is worth a visit. Against: many seeds from one plant | **Four in its whole life.** For: seeds stay rare. Against: after its first year nothing more would come of it |
| **N4.** Old pods | Ripe pods **stay until the plant is cleared**, folded away under the new ones. For: nobody loses seeds by being away. Against: the list grows for years | **They fall when it next flowers.** For: tidy, as in nature. Against: seeds are lost in a few weeks |
| **N5.** Care while it sleeps | **Hidden on its page**, and "Water all" passes over it. For: it needs nothing, so nothing nags. Against: nobody can water it just before spring | **Still possible.** For: freedom. Against: looks like a need |
| **N6.** The replay of a long life | **Winters pass 20 times faster**, and the page gets about 1,500 pictures instead of one for every hour. For: as long to watch and as quick to load as an annual's. Against: small changes from hour to hour are skipped, except in the last ten days | **Everything, evenly.** For: complete. Against: some 35,000 pictures, and half of it a bare bush |
| **N7.** The usual dates of its rest | Worked out from the **usual climate** of the place, falling asleep reckoned a degree early because the first cold spell comes before the averages are that low. For: ready at once for any place. Against: can be a week or so off | **From years of real weather.** For: closer. Against: a big download for every place |
| **N8.** Pressed drawings | **One a year for each stage**, the last. For: each year can be compared with the one before. Against: a year's other flowerings aren't pressed | **One for every flowering.** For: complete. Against: some twenty that look much the same |

It would come in three steps, each with its own PR: **(1)** its life, in the plant core, with trials in the four places; **(2)** its drawing; **(3)** the shelf, the sapling, notices and the journal, with the migration.
