# 0050. The living park (Phase 4, part 5)

Date: 2027-01-01 · Status: **Accepted** by Colin 2027-01-01: 1C, 2C, 3B, 4B, 5A, 6C, 7B, 8A, 9A, 10B, 11B, R1 to R13. Names and votes go by zone instead of region since ADR 0053 (1B)

A garden in each region that nobody owns, tended by everybody, and names by poll. The rules are M37 to M43 of `docs/spec/phase-4.md`, and what a cared-for park gives back (A to D, chosen by Colin 2026-12-31). This asks what they leave open. It is the last part of Phase 4.

Settled and not reopened: the same plants and rules as at home; everybody in the region can water, nobody can cut, move or take out; people from elsewhere can look; only seed that the park doesn't need, counted as a find; the finder names a cross first and a poll with at least five active gardeners settles it; no numbers of who cared how much; a park that nobody visits lives on.

Nothing here depends on outside services. The simulation used NASA POWER's hourly weather for Los Angeles and Seattle.

## How it was tried

Parks were lived through for five years (from 2017, the first year not counted) in the real weather of Seattle and Los Angeles, with the program's own plants, soil and seedlings. Each had annuals, a Winterwake for every eight places and one Goldenbough, and two seeds a week blew in from the wild. Four to six parks of each sort. "Care" is somebody who waters what is dry, on days chosen by chance.

**Plants alive, in a park of 32 places with ordinary soil:**

| | Visits with water each week | January | May | August | October | In flower in a year |
| --- | --- | --- | --- | --- | --- | --- |
| Seattle | none | 11 | 18 | 9 | 22 | 53 |
| | one | 11 | 21 | 12 | 25 | 65 |
| | three | 11 | 21 | 14 | 25 | 69 |
| Los Angeles | none | 8 | 2 | **0** | 0 | 10 |
| | three | 17 | 9 | 4 | 3 | 48 |

**The same park with a stream through half of it** (Decision 2, C), and water for empty places too:

| | Visits with water each week | January | May | August | October | In flower in a year |
| --- | --- | --- | --- | --- | --- | --- |
| Seattle | none | 9 | 19 | 13 | 22 | 66 |
| | one | 11 | 21 | 20 | 24 | 80 |
| Los Angeles | none | 15 | 11 | 11 | 11 | 70 |
| | one | 21 | 18 | 18 | 20 | 113 |
| | three | 23 | 21 | 21 | 22 | 134 |

- **Without help a park in Southern California dies out every summer.** It doesn't rain there for half a year. Three visits a week hardly save it, because seeds don't come up in dry empty soil. Deeper soil, which dries a quarter more slowly, didn't save it either.
- **With a stream it lives on everywhere, and care can still be seen:** with one visit a week there are at least half as many plants again in August, in both cities. More than one a week adds little, so nobody has to come often.
- **Seeds from the wild are needed.** With only its own seed, a park left alone in Seattle had one or two kinds left, and its shrubs had all died. With them about six kinds live in it at a time.
- **Shrubs and trees would fill it.** With at most three in every eight places there is room for annuals.
- **Seed to spare:** 300 to 570 seeds fall in a year. Taking two of every three changed nothing that could be told from chance.
- **Crosses:** each year 3 to 7 kinds of crosses flower there that hadn't flowered there before.

## Decision 1: how large a park is

Places, each for one plant. A gardener has eight outdoors.

| Option | For | Against |
| --- | --- | --- |
| A. 8 places | The same as a garden. Nothing new to draw | Bare: on 97 days a year fewer than three plants, if nobody comes |
| B. 16 places | Small enough for one screen | Still about four plants in a dry August |
| **C. 32 places, in four beds of eight (recommended)** | Looks like a park in every month. Each bed works like a garden, so the soil's rules stay as they are | The page has to show four beds |
| D. 48 places or more | The most to see | More than one looks at closely, and the slowest to work out. Hardly more kinds |

## Decision 2: what keeps it alive when nobody comes

| Option | For | Against |
| --- | --- | --- |
| A. Only rain, and seeds from the wild | The truest | In Southern California it is empty every summer |
| B. Soil that dries more slowly | Simple | Didn't help there in the trial |
| **C. A stream through two of the four beds, which waters them once a week when they are dry. Seeds from the wild blow in everywhere (recommended)** | Alive in every month and every region. The two dry beds are where care counts, and that can be seen | In winter and in rain it makes no difference |
| D. The program sows again when a bed is empty | Never empty | Dying would mean nothing, and nothing would come of itself |

## Decision 3: which regions get a park, and when

| Option | For | Against |
| --- | --- | --- |
| A. All 64 open regions at once | Every park can be visited | Parks that nobody lives near, and much to work out for nobody |
| **B. A region's park begins when its first gardener sets their place there (recommended)** | A park is always somebody's. It needs no work by Colin | The first park is young: it is sown with seedlings, and needs some weeks before anything flowers |
| C. Colin opens each park | Full control | By-hand work, and somebody waits for it |

A park is worked out when somebody looks at it, like a garden. Once begun it goes on, also when its last gardener has left.

## Decision 4: what one watering does

| Option | For | Against |
| --- | --- | --- |
| A. One plant | As at home | 32 taps |
| **B. One bed: every dry plant in it, and its empty places (recommended)** | Four taps at most, and two people can share the work. Seeds come up in empty places too | A little less close to each plant |
| C. The whole park | One tap | The first who comes does everything, and nothing is left for others |

A bed that is moist says so, and can't be watered again before it has dried. So nobody can outdo others.

## Decision 5: which seed can be taken

| Option | For | Against |
| --- | --- | --- |
| **A. From each ripe pod all seeds but one (recommended)** | Easy to understand. In the trial the park didn't suffer. Seed from a good pod goes to whoever comes first, as in any park | Two gardeners can want the same seed |
| B. Only while the park has enough plants | Safest | One can't see why it is allowed today and not tomorrow |
| C. Every gardener gets their own seed from every pod, as from wild plants | Never a race | Then the park isn't real, and its seed is no surplus |

It counts among the three finds of the week, whichever option.

## Decision 6: how the park spreads into the wild (B)

| Option | For | Against |
| --- | --- | --- |
| A. The region's shares of colours and forms shift slowly toward the park's | Smooth | Can hardly be noticed, and the files for the regions would have to change by themselves |
| **B. Each week up to 4 of the region's about 30 wild plants are children of plants that bore pods in the park in the four weeks before. Only plants of one kind, not crosses (recommended)** | Can be noticed: a wild plant's page says "its seed came from the living park". The number of finds stays the same. Crosses stay a reason to go to the park | The wild plants of a week then depend on the park, so each week's children have to be kept |
| C. As B, and crosses too | The richest | A wild plant can then be a cross that isn't identified, and everything that deals with wild plants has to learn that |

Without a park, or if nothing bore pods, the wild stays as it is today.

**Colin chose C, 2027-01-01.** So:

- A wild plant can be a cross. It has the name that the cross has in the region's park. If nobody has identified it yet, it has its made-up name and its parents aren't told. It can't be identified in the wild, only in the park.
- A find from it is a seed of that cross, with a label like that of any bred seed. Its gardener identifies it in their own garden, as they would a gift.
- Pollen from such a plant keeps its cross, as P2 of ADR 0049 says for a neighbour's. The table for pollen from outside gets room for it.

## Decision 7: to whom the park's pollen goes (C)

The park takes over the 15% that M30 keeps for other gardens, until there are open gardens in the region that share pollen; then they share it.

| Option | For | Against |
| --- | --- | --- |
| A. Only to open gardens, as written in the spec | Opening one's garden is worth something more | Closing it is a choice for privacy, and would cost something |
| **B. To every garden outdoors in the region (recommended)** | The park belongs to nobody, so nothing is given away: neither who lives there nor whose garden is open. It is like wild pollen | Changes what was written for C |

Pollen goes only from the park outward, and to the park only from the wild. Pollen from gardens would show everybody in the region what somebody nearby is growing.

## Decision 8: how far an official name reaches

Most guests will have a region to themselves. A cross of Summer ember and Spring lantern can arise in any park.

| Option | For | Against |
| --- | --- | --- |
| A. Only in its own park | Each region has its own names | The same cross has several official names. Five active gardeners in one region may never come together |
| **B. In all parks: the first who identifies a cross in any park is its finder everywhere (recommended)** | One name for one cross. Everybody can vote, so that polls can happen at all | Those who come later find fewer crosses to name |

In a gardener's own garden their own name for the cross stays (M43).

**Colin chose A, 2027-01-01, with a poll that ends after a set time and is won by the most votes.** That replaces M41's half of the active gardeners and its five. Read so:

- The finder's name is used at once, marked as proposed, and stands first. Each other gardener of the region can suggest one.
- The poll lasts two weeks. The name with the most votes wins, however few voted. If there is a tie that includes the finder's name, or nobody votes, the finder's name stays. In any other tie, the one suggested first wins.
- It begins once at least two gardeners live in the region. Until then the finder's name stays proposed, so that somebody who joins later has a say.

## Decision 9: who votes

| Option | For | Against |
| --- | --- | --- |
| A. Gardeners of the region where the cross was found | They know the plant | Rarely five |
| **B. Every gardener who has looked in during the last four weeks (recommended)** | Fits 8B. That is also who counts as active | Some vote on a plant they haven't seen, so the poll shows its picture |

**Colin chose A, 2027-01-01.** With 8A's poll nobody has to wait for five.

## Decision 10: whose name stands in the park's journal (D)

The journal says what flowered, what was found and who watered, by name and without numbers.

| Option | For | Against |
| --- | --- | --- |
| A. Everybody's, unless they switch it off | The liveliest | Somebody can find their name there before they knew |
| **B. Asked once, the first time a gardener waters or identifies something there. Until then "somebody" (recommended)** | Everybody has chosen | One question more |
| C. Nobody's | Nothing private | People don't see that they look after it together |

Whoever names a cross is its finder by name for everybody, so that is said before they name it.

## Decision 11: zones, so that parks differ from place to place

Colin, 2027-01-01, on R3: could seven regions, one in the middle and the six around it, make a zone with its own set of starting breeds?

**Yes, and nearly for free.** The hexagons are made that way: each of size 2 holds seven of size 3, one in the middle and six around it. So a region's code already tells its zone, and nothing has to be drawn or stored. The 64 open regions lie in 17 zones. Three of those are open in full (around Portland, Roseburg and Visalia). Los Angeles and San Diego share one. Seattle, Vancouver and Portland are in three different ones.

There are seven annuals, one shrub and one tree today. So a zone's own breeds are a choice among these, in its own colours and forms.

| Option | For | Against |
| --- | --- | --- |
| A. Only the park's first sowing follows the zone | The least to build | The two seeds a week from the wild bring every kind, so parks would soon grow alike again |
| **B. Each zone is home to four of the seven annuals, in the park and in the wild. Three of four annuals that grow there are of those, and the others are rare guests. The zone also has a colour and a form that are more common there (recommended)** | Zones differ for good. Something uncommon can still turn up. A seed from another zone is worth giving | A new version of what grows wild, which starts on a Monday and has to be tried with thousands of plants |
| C. As B, and the other three never grow there | The strongest difference | Whoever lives there meets them only on the shelf or through others |

With B:

- The program chooses the four, always the same ones for a zone. Zones side by side never have the same four, and among the four there is always one for spring, one for summer and one for autumn or winter.
- Winterwake and Goldenbough grow in every zone. The seed shelf stays the same for everybody.
- A new kind, when there is one, can have home zones from its first day. That is where zones will differ most.
- Regions within a zone still differ a little, as now (ADR 0046, 4C).
- The map and the park say which zone it is only if the front end finds that useful.

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| R1 | The park is called after its region, "Seattle's living park". It is a made-up place, and isn't put in one of the region's real parks | Nothing is claimed of a real place |
| R2 | Its weather and seasons are those at the middle of the region | M2: nobody's hexagon |
| R3 | It is sown with five annuals of its zone and a Winterwake in each bed, and one Goldenbough, in the wild forms of its region | Decision 11 |
| R4 | Two seeds a week blow in from that week's wild plants. At most three shrubs or trees come up in each bed | The trial |
| R5 | Insects work there as in a garden: its own plants first, and a tenth from the wild | M30 |
| R6 | Everybody sees the park by their own time of day, as on a visit. Nothing in it is hidden as a first flower, because nobody owns it. Hidden traits show once the plant shows them | ADR 0047, Y8 |
| R7 | Identifying needs the cross in flower and both kinds known, as at home. It is done once for everybody | M33, M40 |
| R8 | The herbarium counts only what one has grown. What is seen in the park counts as a kind one has met | X5, ADR 0049 3B |
| R9 | The region gets one notice in a dry spell, in the list only, when one of the beds without the stream is dry, and not again for two weeks | Section 5 of the spec |
| R10 | No needs, meters or warnings of single plants. A bed is moist, drying or dry | Nobody is to blame when a plant dies |
| R11 | Nobody can name a plant in the park. Its crosses are named, and its varieties aren't | Keeps polls to one thing |
| R12 | A name is looked at by the same rules as names of gardeners. Colin can take one off; the made-up name then stands in, and the finder stays credited | M42 |
| R13 | When somebody leaves, their name goes from the journal and as finder. What they named keeps its name | M20 |

## To build

Each step has its own migration, request and go-ahead.

1. **The park** (migration 0037, request 0026): the zones, growing, looking, watering, taking seed, the notice. The program works it out as a garden of four beds, so a garden has to be able to belong to nobody.
2. **What it gives back** (0038, 0027): children in the wild, crosses among them, pollen for the gardens, the journal.
3. **Names and polls** (0039, 0028): identifying, the finder's name, and then the poll. The poll can wait until a region has two gardeners.

Pollen between gardens (ADR 0049, step 2) doesn't come with the park, if Decision 7 is B. It waits until two gardeners share a region, and so do the polls.

Tests: a park comes out the same in whichever order people look at it and water, and two who water or take the same seed at once don't get in each other's way; it has at least three living plants on 350 days of each year alone, in Seattle and Los Angeles; the first real plant is unchanged; nothing says more about a gardener than they chose; and a year without a visit is worked out quickly enough, in parts if needed.

## One-person test

- No new service, and no by-hand work but taking off a name.
- A park is one more garden to work out, and only when somebody looks. In the trial a year took a few seconds of computing, without the database. A park that nobody opened for months has to be caught up in parts.
- The riskiest part is step 1: until now every plant belongs to a gardener, in many queries.
- Step 3 has the least to give while there are few guests. It can be left out without loss to the rest.

## Decision

**Accepted by Colin, 2027-01-01: 1C, 2C, 3B, 4B, 5A, 6C, 7B, 8A, 9A, 10B, 11B.** Colin's own: 6C, 8A with a poll that ends by itself, 9A, and the idea of zones.

## Step 1 as built

2027-01-01, migration 0037. Where the text above left something open:

- **Shrubs and the tree begin as saplings,** so that something stands there from the first day, in winter too. The annuals begin as seeds and wait for their season.
- **The fifth annual in a bed** is one of the zone's four a second time, another one in each bed by chance.
- **A seed of a shrub or tree waits** on the ground while its bed has three that live.
- **The stream and the wild seeds come on Mondays** at the start of the park's day.
- **A bed is dry** when its plants and empty places hold less than 30% of their water on average, and drying below 60%, or if a single one is below 30%. Watering fills those below 60%. A bed that is moist can't be watered, so that of two who water at once one is told that it is done.
- **The park's pods have three seeds like all others,** so two can be taken. Pods that no one opens fall with their plant, and what was taken doesn't fall.
- **A taken seed is a gift from the park** in the program, with a label and its parents. It says "from Seattle's living park", also when it is given on, as a find says where it was found. So a giver tells their region by it. Nobody has to give such a seed.
- **Unidentified crosses** are shown as such until step 3.
- **The list of parks tells that somebody lives there** (G39).
- **Zones count in the wild from Monday 2027-01-11,** so that no week that somebody has seen changes. A park goes by them from its first day.

**Tried** with the program itself and a real database: left alone from April on for a year of real weather (2018), Seattle's park never had fewer than five living plants, and Los Angeles' never fewer than four. A year takes half a minute to work out.

## What was recommended

**1C, 2C, 3B, 4B, 5A, 6B, 7B, 8B, 9B, 10B,** with R1 to R13.
