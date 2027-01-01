# 0049. Pollen from outside the garden (Phase 4, part 4)

Date: 2027-01-01 · Status: **Accepted** by Colin 2027-01-01: 1A, 2A, 3B, 4B, 5B, 6B, 7B, P1 to P11

How insects bring pollen from the region's wild plants and from other open gardens. The rules are M30 to M36 of `docs/spec/phase-4.md`, which is approved. This asks what they leave open.

Settled and not reopened: four sources with the shares 50, 25, 15 and 10%; wild pollen first; insects keep to one region; only open gardens give and get; an unknown parent stays unknown until the cross is identified in flower and its kind is known; the greenhouse and pollination by hand stay as they are.

Nothing here depends on outside services, so nothing was looked up.

## How it was tried

Gardens were lived through for six years in Seattle's real weather (2017 to 2023), with the program's own plants, its insects' numbers and the wild plants that the program draws for that region (of the same weeks ten years later, since nothing grew wild before 2026). Eight gardens had a shrub and six annuals outdoors, four had two annuals. They were always looked after, so these are the most pods one can have. Plants with a mutated branch, or that refuse their own pollen, weren't in it.

Of 100 insects' pods in the larger garden:

| | Own pollen | Other plants of the garden | Open gardens | Wild plants |
| --- | --- | --- | --- | --- |
| Today | 65 | 35 | – | – |
| With wild plants, 1B below | 63 | 28 | – | 9 |
| With wild plants, 1A below | 67 | 20 | – | 13 |
| And one open garden in the region | 60 | 20 | 10 | 10 |
| And three open gardens | 59 | 18 | 14 | 10 |

- **Wild pollen is now and then, not all the time.** The larger garden bears about 110 insects' pods a year, and 11 of them have a wild parent. In 9 of those it is of another kind, so a cross. About one of the 11 comes from an uncommon plant.
- **Some wild plant that fits is nearly always in flower** in the hours in which insects fly (96 of 100). So the wild share never stays away for long.
- **M30's shares hold** (Z10). Own pollen gets more than half because often nothing else in the garden is in flower.
- The insects are no busier than today. Pollen from outside takes the place of other pollen and adds no pods.

## Decision 1: who gets the share of a source that has nothing in flower

M30 says the others get it, and ADR 0045 says that a garden without neighbours and wild flowers works as today. Shared out in proportion, it wouldn't: a garden by itself would go from half and half to two thirds own pollen.

| Option | For | Against |
| --- | --- | --- |
| **A. All the others, in proportion** | The plainest reading of M30 | Without neighbours, own pollen grows from 50 to 59% and wild pollen from 10 to 12% |
| B. First the garden's other plants, and the plant itself if there are none (recommended) | Own pollen stays at half while another plant at home is in flower. Without anything outside, all is as today. Outside never brings more than its 25% | One more rule to explain |

**Colin chose A.** In the simulated larger garden that is 14 pods a year with a wild parent instead of 11, and 18 crosses among its own plants instead of 25 (32 today). A garden with nothing outside gets two thirds own pollen where it had half, which changes that remark in ADR 0045.

## Decision 2: which wild plant the pollen is from

| Option | For | Against |
| --- | --- | --- |
| **A. One of those on the region's map this week that is in flower and can be crossed (recommended)** | The other parent can be looked for on the map that week, which is a clue for who wonders. Nothing new to invent | Next week it has gone from the map |
| B. Only those in the open country, not in parks | Truer for a garden outside the town | Fewer kinds. Nobody would notice why |
| C. A plant made up for each visit | Never the same twice | Nothing to look for, and it isn't the region's |

## Decision 3: when a gardener knows a kind (M33)

To identify a cross, its outside parent has to be of a kind that the gardener knows. There are nine kinds so far.

| Option | For | Against |
| --- | --- | --- |
| A. Once they have grown it or taken home a find of it | Nothing new to keep | Seeing it isn't enough, against M33 |
| **B. That, or once they have looked at one closely: in the wild, in a park, or in another's garden (recommended)** | As M33 says. A reason to look around | The page has to say what was looked at, and the program keeps a list of kinds for each gardener, never of plants or places |
| C. All nine are always known | Nothing to build | Identifying is then the same as today, and the mystery is gone |

If the kind isn't known, the page says so: "Its other parent is a kind you haven't met." The cross can be identified later, at any flower of it.

## Decision 4: when to build pollen between gardens

It is the larger half of this part, and it does something only when two open gardens lie within one region, which is about 120 km across. The first guests live from Southern California to British Columbia.

| Option | For | Against |
| --- | --- | --- |
| A. Right after the wild pollen | Ready when somebody joins nearby | Perhaps nobody does for a long time, and it has to be kept working meanwhile |
| **B. Wild pollen now. Between gardens once two gardeners share a region, or with the living park, whichever is first (recommended)** | The park feeds insects in the same way (spec, section 5), so it is then tried with something real. A single gardener has all of step 1 | A neighbour who joins waits for it |
| C. Never | Least to keep | Takes back Colin's choice of 5D |

Decisions 5 to 7 settle how it will work, so that step 1 is built to fit.

## Decision 5: how a garden learns what flowers next door

What insects did must come out the same whoever looks, and whenever (Z8). So a garden that was left for a month has to be known before its neighbour's insects can be worked out.

| Option | For | Against |
| --- | --- | --- |
| A. Hour by hour, both gardens worked out together | Exact | Gardens block each other, which has happened before. All gardens of a region hang together |
| **B. Each open garden writes down once a day what is in flower, and insects elsewhere use yesterday's list (recommended)** | Lists never change, so nobody waits for anybody. Flowers last about a week, so a day hardly matters | A few rows a day for each open garden, deleted once used. If a garden can't be worked out because of a fault, its list for that day stays empty for good, and the others go on |
| C. Once a week | Fewer rows | Most flowers would be over, and insects would bring pollen of flowers that are gone |

## Decision 6: that neighbours find out they are neighbours

**This needs Colin's eye.** By M34, identifying a cross names the other garden: "from Ada's Quiet Harbour". As insects keep to one region, that tells that Ada lives within about 120 km. Leaving out Ada's name wouldn't help, because her garden is open and shows what she grows. Gifts avoid this (ADR 0048, 5D).

| Option | For | Against |
| --- | --- | --- |
| A. As M34 says: whoever opens their garden takes part | No switch | Opening a garden then tells of one's region, which nobody was told when they opened it |
| **B. A switch of its own: "Insects may carry pollen between my garden and others in my region". It says that neighbours can find out that one lives nearby. Off until chosen, and only for open gardens (recommended)** | Nobody is found who doesn't want to be. Visits stay as they are | One more switch. Few take part until they know of it |
| C. Say only "from another garden", and show no name of a cross | No switch | It can still be guessed by visiting, and the nicest part is lost |

## Decision 7: whether a neighbour hears that their plant became a parent

| Option | For | Against |
| --- | --- | --- |
| A. No (recommended) | Quiet. Whoever likes can give them a seed of it | The neighbour may never know |
| **B. Once it is identified: "An insect carried pollen of your Quiet Harbour to Ben's garden"** | A pleasant surprise | One more notice, and it tells what goes on in Ben's garden |

**Colin chose B.** It is told once for each cross that is identified, in the list only, and only while both still have the switch of Decision 6 on, because it tells each of them that the other lives nearby. The text of the switch says so. It comes with step 2.

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| P1 | It starts in the hour in which the program first runs with it. No earlier pod changes, and insects fly as often as today | M35 |
| P2 | The pod keeps its own copy of the pollen's genes and of its parent's kind, cross and generation. It doesn't point to the other plant | A wild plant is gone after a week, and a neighbour can leave. As with gifts |
| P3 | Before it is identified, the page says "The pollen came from outside", and not whether from the wild or from a garden | M33 |
| P4 | If the other parent is of the same kind as the plant, there is no cross to identify. The page says at once "from a wild First annual" or, from a garden, whose | The gardener grows that kind already |
| P5 | Once identified, the gardener sees the kind, the region and the date, but not in which park it grew | Nobody was there to see it |
| P6 | Visitors and the label of a gift say only "a wild Summer ember" or "a plant of another garden", without region or name | Otherwise insects would tell where a gardener lives, whom nobody asked |
| P7 | Nothing says that a wild parent was uncommon, and nothing tells of hidden genes | X2, M34 |
| P8 | A wild parent counts as generation 0, like a seed from the shelf. A neighbour's counts as it does at home | F24 |
| P9 | The region is that of the place where the garden was at that hour. Where no region is open yet, insects stay in the garden | M1 |
| P10 | If a cross with another garden's cross arises, that one keeps its name, as in a gift. When its owner leaves, their name goes, and pods and seeds stay | ADR 0048, 3A and G10 |
| P11 | Seeds with an outside parent fall, come up, can be kept, given and named like any others | Nothing new to learn |

## To build

**Step 1, wild pollen.** Migration 0036, request 0025 to the front end.

- A table for pollen from outside, to which a pod can point instead of to a plant in the garden. No value in an existing row changes.
- `Insects` chooses the source first and then the plant. The shares go into `rules/garden-rules.json`.
- The list of known kinds. What a gardener has grown or found is on it from the start.
- Every page that reads a pod's second parent learns that it may be no plant: pods, drawer, family tree, journals, herbarium, varieties, gifts, visits and the removal of a garden.
- Tests: Z1, Z4, Z8 with a region opened while nobody looked, Z10 with the simulation above, and every page with such a pod.

**Step 2, between gardens,** when Decision 4 says. A migration, request and go-ahead of its own. Tests: Z8 for a region of gardens looked at in any order, Z9 with ten gardens after a month away, and nobody in any answer who hasn't switched it on.

The plant core isn't touched.

## One-person test

- No new dependency and no service. Step 1 adds nothing that runs by itself.
- No by-hand work for Colin.
- The riskiest part of step 1 is that several pages expect two plants as parents. Gifts already taught most of them to do without.
- Step 2 is the first thing that ties gardens to each other. That is why it has lists that never change, and why a fault in one garden leaves only its own list empty.

## Decision

**Accepted by Colin, 2027-01-01: 1A, 2A, 3B, 4B, 5B, 6B, 7B**, with P1 to P11.

## What was recommended

**1B, 2A, 3B, 4B, 5B, 6B, 7A**, with P1 to P11.

## Step 1 as built

2027-01-01, migration 0036. Where the text above left something open:

- **A garden gets wild pollen from its `wild_from` on**, which is set when the program first works that garden out. A region that is added to the arboretum later has an `open_from`, the Monday after its file was written, so that no hour that somebody has seen changes.
- **Kinds ever planted count as known**, also if the plant is gone. So do wild finds, sown or not.
- **Who gets a gift identifies its cross as always** (ADR 0048, G6), without being asked whether they know the wild parent's kind. A label never says that an unidentified parent is wild, and a refusal would.
- **A plant with a wild parent can start a line, but isn't counted as part of one,** because both parents of those have to be plants of the garden, as before.
