# 0052. Birds that bring seeds from other zones

Date: 2027-01-01 · Status: **Accepted** by Colin 2027-01-01: 1C, 2A, 3B, 4B, V1 to V8 (3B is Colin's own)

Colin's idea, accepted as a small step of its own (ADR 0051, 5B): migratory birds leave seeds from other zones in the wild, and so now and then in parks. This asks for the numbers.

## What is known

- **Birds do carry seeds that far, but seldom.** Of 408 migrating birds caught on their way to the Canary Islands, five (1.2%) carried seeds, 45 in all, and some came from more than 300 km away ([ScienceDaily, 2016](https://www.sciencedaily.com/releases/2016/03/160322100510.htm)). A model of fruit-eating birds on migration puts the longest flights with a seed at 58 to 521 km, depending on the plant ([Dryad](https://datadryad.org/dataset/doi:10.5061/dryad.bnzs7h4pw)).
- **Zones lie that far apart.** From the middle of one zone to the next is about 300 km.
- **In autumn** the birds are on their way from June to January, most of them from mid-August to mid-October ([Audubon](https://www.audubon.org/news/its-summer-and-means-fall-migration-already-underway)). For spring, March to May is the usual span; no source for its exact weeks was looked up.
- **There is always something to bring.** The program's own lists were compared. Each zone is home to four of the seven annuals. Every zone within 500 km has one to three that aren't at home where the bird lands.
- **At the ends of the map one season is silent.** Around San Diego and Los Angeles nothing comes in spring, and around Prince Rupert nothing in autumn.

## Decision 1: from how far

| Option | For | Against |
| --- | --- | --- |
| A. Only from a zone next to it, within 500 km | True to what birds do | The same one to three zones every year |
| B. From any zone on the way, up to 1,500 km | The most variety | Much further than a seed travels in a bird |
| **C. Three of four from within 500 km, one of four from up to 1,500 km (recommended)** | Mostly true, and now and then a story: a plant from San Diego in Oregon | The far ones are a fairy tale, if a small one |

In spring they come from the south, in autumn from the north.

## Decision 2: how often

| Option | For | Against |
| --- | --- | --- |
| **A. One plant in each week from mid-March to the end of May and from mid-August to the end of October (recommended)** | Something to look out for in two seasons. About 22 of a region's 1,500 wild plants in a year, so zones stay different | More often than in nature |
| B. In every second of those weeks | Closer to nature, and more of a surprise | Who looks in seldom may never meet one |
| C. Up to three a week | Easy to find | Zones begin to look alike in those months |

## Decision 3: what the bird brings

| Option | For | Against |
| --- | --- | --- |
| A. An annual that is at home there and not here, in that zone's colour or form about half the time (recommended at first) | One can see that it is a stranger | The program chooses a little |
| **B. Any kind that grows there (Colin)** | Simplest, and nothing is chosen for show | Often it looks like everything around it |
| C. As A, and sometimes a child of a living park there | Parks far apart would give to each other | Each park would depend on others, and those on others again. After a break all of them would have to be worked out together, week by week. That is the riskiest thing so far |

ADR 0051 proposed that it could be a park's child. A and B leave that out because of what it costs. It could be added later without changing what was seen.

## Decision 4: what the page says

| Option | For | Against |
| --- | --- | --- |
| A. "A bird brought its seed from far away" | A riddle | Nothing to find out |
| **B. "A bird brought its seed from around Eugene" (recommended)** | A reason to look at the map, or to think of somebody there | None for anybody's privacy: the seed is from the wild, and every region on the map can be named, whether somebody lives there or not |

It names one region of that zone, chosen by chance.

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| V1 | It takes the place of a common wild plant, so there are as many plants and finds as before | ADR 0018 |
| V2 | It is an ordinary wild plant otherwise: it can be found, its pollen can reach gardens, and its seed can blow into the park. Parks need no rule of their own | One rule for all |
| V3 | It does what its kind does in the season of the region where it landed | It grew up there |
| V4 | The label of a seed from it keeps where the bird came from, and so does the origin of a plant from that seed | The souvenir of a journey nobody made |
| V5 | It carries no hidden traits that aren't found in the wild, and nothing says whether it is uncommon | X2 |
| V6 | It counts from a Monday after it is built. No week that somebody has seen changes | ADR 0046 |
| V7 | No notice | J13 |
| V8 | Nothing ever comes from a garden | Nobody is told of |

## To build

Small: a new version of the wild populations with the numbers above, `WildFlora`, migration 0039 for what the label keeps, and request 0028 (one sentence on a wild plant, a found seed and a label). What grows is still worked out from the region and the week, so no garden or park waits for another.

## One-person test

No new service, and nothing to look after by hand.

## Accepted

**1C, 2A, 3B, 4B,** with V1 to V8 (Colin, 2027-01-01). With 3B the seed is drawn just as that zone's own wild plants are: its kinds in their shares, and uncommon ones as often. 3A was recommended.

## As built

2027-01-01, migration 0039, `wild/wild-populations.v0003.json`.

- **It counts from Monday 2027-03-15.** That is the first week in which birds fly, so nothing that grows before changes. A week has a bird if its Monday lies within one of the two spans: 22 or 23 weeks a year.
- **Regions are compared, not zones.** The bird comes from an open region of another zone whose middle lies at least one degree of latitude further south, or north. All within reach are equally likely. If none is nearby, one further away is taken, and the other way round. So over a year 20 to 35% come from further than 500 km.
- **Eight regions have a silent season:** nothing comes in spring to San Diego, Los Angeles, Long Beach, Anaheim and Palm Springs, and nothing in autumn to Kitimat, Prince Rupert and Terrace.
- **It never takes the place of a child of the park,** so there can be five plants in a week that came from elsewhere.
- **Pollen from such a plant** is told as pollen from the wild, as before, without the bird.
