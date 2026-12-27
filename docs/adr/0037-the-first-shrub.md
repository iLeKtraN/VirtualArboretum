# 0037. The first shrub

Date: 2026-12-26 · Status: **Proposed**, waits for Colin. Nothing is built yet

Phase 3, part 3 (`docs/spec/phase-3.md`, F30 to F35) asks for one shrub that is always on the seed shelf, flowers after 2 to 3 months, lives for years, rests in winter outdoors, asks for less than an annual and doesn't cross with the annuals. This proposes its genes, numbers, looks and name. It answers W9 and the shrub half of W10. A founder can never be changed once it is in the database (ADR 0014), so nothing is loaded before Colin accepts it.

Settled and not reopened: the growth form gene and the cycle of stages (ADR 0010), a faster pace gene for longer lives (ADR 0002), one shrub before any tree (ADR 0034).

## What it would be like, with the recommended options

| | First annual | The shrub |
| --- | --- | --- |
| First flower, in the greenhouse | day 16 | about day 75 |
| Flowers for | about 6 days, once | about 3 weeks, again every 8 weeks while it is awake |
| Lives | 4 weeks | about 4 years where it never rests, 6 in Seattle, 7 in Oslo |
| Water every | 2.6 days | about 6 days |
| Food every | 9 days | about 4 weeks |
| Left alone while awake, it dies after | 7 days | about 2 weeks |
| Left alone in its winter rest | (dies of frost) | loses nothing |

Outdoors, worked out from rough monthly figures for each place. The engine isn't built for shrubs yet, so these come from a small calculation and will be measured again before the shrub is loaded:

| | Seattle | Oslo | Phoenix | Singapore |
| --- | --- | --- | --- | --- |
| Awake | 10 April to end of October | 7 May to end of September | All year | All year |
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
| **A. By the climate of its place: the same growing season by which seeds sprout, when the usual temperature is 10 °C or more (recommended)** | The page can tell the date long before. Already built for seeds | A warm November doesn't keep it awake |
| B. By the weather: after a run of cold days, and again after a run of warm ones | Closer to nature | No date can be told, and a warm week in January could wake it into frost |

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

Other genes, with A: single white flowers with hidden red and double ones, flat leaves without glands, few hairs, about 130 cm tall, good against drought, no hidden trait awake or primed. Colours, petals, leaves and all hidden traits use the same genes as in the annuals, so nothing new has to be drawn for them.

## Decision 9. Its name

It needs a genus of its own, because it doesn't cross with *Horanthus*.

| Option | Latin name | Meaning |
| --- | --- | --- |
| **A. Slumberbush (recommended)** | ***Hypnanthus frutescens*** | Sleeping flower, growing into a shrub (Greek *hypnos*, sleep) |
| B. White thicket | *Thamnanthus albus* | White shrub flower (Greek *thamnos*, shrub) |
| C. Winterwake | *Hibernanthus candidus* | Shining white winter flower |

A web search on 2026-12-26 found no plant or animal by any of the three genus names. The full name registers were not searched one by one. As with the annuals, the name can't be changed once it is loaded.

## Small rules

- **S1.** In the greenhouse it never sleeps and flowers all year round. *Instead:* a cool greenhouse with a winter.
- **S2.** Asleep, it uses no water or food, its stress fades, and it wakes with moist soil. *Instead:* it wakes as dry as it fell asleep.
- **S3.** Hours asleep don't count towards how well it has been looked after, as with seeds that rest. *Instead:* count them as good care.
- **S4.** Moved indoors while asleep, it wakes. Moved outdoors in winter, it goes to sleep. *Instead:* it can't be moved while asleep.
- **S5.** There is a notice when it goes to sleep and when it wakes. *Instead:* only in the journal.
- **S6.** Pollen between a shrub and an annual isn't offered, and insects don't carry it. *Instead:* it can be tried and never gives a pod.
- **S7.** A mutated branch stays for all its years, until it is cut. *Instead:* it is gone after the winter.
- **S8.** The sapling is on the shelf for the whole spring, is planted straight from there, and starts with its leaves: about 2 weeks ahead. *Instead:* only two weeks a year (the starting value of ADR 0018), or kept in the drawer.
- **S9.** A shrub isn't asked to be guessed about how many days it will live, only its first flower and its height. *Instead:* all three, and years to wait for one.
- **S10.** Removing spent flowers lengthens the flowering it is in, as with annuals. *Instead:* it brings the next one sooner.
- **S11.** Its journal has a heading for each year. A replay takes as long as an annual's and passes quickly over the winters. *Instead:* leave the winters out.

## What it takes

- `rules/core-rules.v0003.json`, with a growth form of its own for the shrub: stages that repeat, rates for water, food and stress, and its rest. The annuals' numbers stay as they are, and a test proves that their lives do (G21 stays open).
- `catalogue/gene-catalogue.v0003.json` and `founders/shrub-01.json`, both loaded with a migration.
- Migration 0021: whether a plant started as a seed or as a sapling. The saved state of a plant needs no new format: it has a place for rest and for the number of flowerings since ADR 0010 and 0015.
- One-person test: no new service, dependency or job.

It would come in three steps, each with its own PR: **(1)** its life, in the plant core, with trials in the four places; **(2)** its drawing; **(3)** the shelf, the sapling, notices and the journal, with the migration.
