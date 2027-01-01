# 0046. The wild (Phase 4, part 1)

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-31: 1C with theme parks and other places that invite visitors, 2B, 3B, 4C from the start, 5B, 6B, 7B, X1 to X8

How the region's map, its parks, wild plants, finds and sightings work. The rules are M1 to M11 of `docs/spec/phase-4.md`, which is approved. This asks what they leave open. It is useful with a single gardener.

Settled and not reopened: regions of H3 size 3, 3 to 12 parks from a list reviewed by hand, wild plants worked out on view, three finds a week each, mutations as rare as anywhere (ADR 0018, 0045).

## Are there enough real parks? (W8)

Counted in Wikidata on 2026-12-31: parks, protected areas, gardens and resorts, with all their subtypes, whose point lies in the region.

| Region | Listed |
| --- | --- |
| Seattle | 548 |
| Portland | 1,139 |
| Oslo | 590 |
| 36 regions at random places on land, anywhere on Earth | 13 had three or more, 9 had one or two, 14 had none |

- **Where people are likely to live there are far too many**, so the work is choosing, not finding. The 14 without any were in places such as the Sahara and Siberia, but also in the Brazilian and Chinese countryside, where the list must be incomplete.
- **Made-up glades (M3) are needed**, and then such a region is as good as any other.
- **The list can't be used unread.** Among Seattle's best known were two zoos, an aquarium and a theme park, and a national forest that reaches far beyond the region is one point in it.

W8 can close with that.

## Decision 1: how a region's parks are chosen

| Option | For | Against |
| --- | --- | --- |
| A. By hand from scratch | The best choice | Slow for each region |
| **B. A small program proposes about 20, best known first and spread over the region; Colin strikes out or swaps (recommended)** | Minutes for a region. The program runs only then, never while somebody plays | Best known is often in the city, so the spread has to be forced |
| C. The program chooses alone | No work | Zoos and theme parks, and nobody has looked for sites such as burial grounds |

**Colin chose C, 2026-12-31.** Theme parks are welcome: they are places that invite visitors, just where a travelling gardener might really go. The same holds for zoos, aquariums and resorts. So:

- The program chooses by itself: places that invite visitors, best known first, spread over the region, and not too many of one type.
- It leaves out by type what ADR 0018 rules out (burial grounds, private homes) and what no longer exists or has no name.
- A list needn't be read before a region opens, which changes S9 of ADR 0045 and M3 of the spec. Colin can strike a place out at any time; that counts from the next Monday (X6).
- The result is a file for each region, with its name, and each place's name, type and point. The program runs when a region is added, never while somebody plays.
- Names are used only to say what a place is. Before the arboretum were ever opened to the public, commercial names would need a check (ADR 0018).

## Decision 2: how many wild plants there are each week

Everybody takes three. The number decides how long a look around takes.

| Option | For | Against |
| --- | --- | --- |
| A. About 12 | Seen in a minute | Three of twelve is hardly a choice |
| **B. About 30: 12 in the open country and 18 shared out among the parks (recommended)** | A real choice, and each can be looked at closely. The same number in every region, however many parks it has | In a region with 12 parks each park has one or two |
| C. About 100 | A landscape | Nobody looks at a hundred closely, and the page has to draw them |

With the 20% up or down of ADR 0018, and never fewer than 24.

## Decision 3: how the seasons show

| Option | For | Against |
| --- | --- | --- |
| A. Every wild plant stands in flower, all year | Simplest. Flowers are what one wants to see | Flowers in the snow in Oslo |
| **B. Each kind flowers in its season, and otherwise stands with leaves or ripe pods. The number stays the same (recommended)** | True to the season. In winter one chooses by the shape and the pods, and the colour is a surprise | More states to work out |
| C. Fewer plants in winter | Truest | For months there is little to do, more so in the north |

## Decision 4: where wild forms come from

Q2 of the spec: wild forms of the nine kinds first.

| Option | For | Against |
| --- | --- | --- |
| A. A list of about 30 written by hand | Each is known and tried | Everybody finds the same ones, and within a year all are known |
| **B. A wild population for each kind: for every gene, which forms occur and how often. Each plant draws its own from that (recommended)** | No two are quite alike. One reviewed page for each kind. Tests can count what comes out | The shares have to be tried with thousands of plants |
| C. As B, and each region has shares of its own, drawn once: more yellow here, taller there | Regions differ, which makes later gifts and travels worth more | A region can be dull by bad luck, so the shift has to be limited |

B was recommended for now, and C as soon as there is a second region. **Colin chose C from the start, 2026-12-31:** many of the first guests live far apart, from Southern California to the coast of British Columbia, so there are several regions at once. The regions along that coast are prepared in advance.

What that means for later parts, to be looked at in their designs: among guests who each have a region of their own, pollen between gardens (part 4) will be rare, and a living park (part 5) may have a single carer. Visits, gifts of bred seeds and polls reach across regions and matter more.

What the populations hold: the colours, petals, leaves, heights and timings that the nine kinds have among them, and single hidden copies of what breeding can bring out. About 1 plant in 10 is uncommon, in parks 15 in 100: a colour or form that its kind doesn't have on the shelf, or one copy of a rare trait's first step. **No wild plant shows a hidden trait**, and a test checks that over many thousands.

## Decision 5: which genes a find has

| Option | For | Against |
| --- | --- | --- |
| A. Exactly those of the plant it was taken from | What you see is what you get | No surprise. Everybody who takes it has the same plant |
| **B. It is a seed of that plant with its own pollen, by the same rules as at home (recommended)** | Mostly like the plant, sometimes not: what was hidden can come out. Each gardener gets a seed of their own. Uses what exists | A gardener may be let down when the yellow one comes up white |
| C. It has another wild plant as its second parent | The most surprises | Often unlike what was chosen, so choosing means less |

The seed is settled by the plant and the gardener, so that trying again gives the same one.

## Decision 6: what the seasonal sighting is

| Option | For | Against |
| --- | --- | --- |
| A. One a year | Special | Easily missed for a whole year |
| **B. One for each season, two weeks long, on days that differ from year to year (recommended)** | Always something to come. Four scenes to design | Fewer surprises after the first year |
| C. One a month | Much to see | No longer special, and twelve scenes to design |

The four to start from: a meadow of Spring lantern; a slope of Summer ember at its height; an old Goldenbough in full leaf and pod; Winterwake in flower as the cold ends. In the tropics they follow the wet and dry seasons, as the seed shelf does.

## Decision 7: how a gardener looks around

The front end designs it. This is what the API makes possible.

| Option | For | Against |
| --- | --- | --- |
| A. One map with every plant on it | Everything at a glance | A search for the best dot, not a walk |
| **B. The map shows parks and open country. Opening one shows its plants, drawn as they are (recommended)** | Like going there. One looks at plants, not at dots | A few more taps |
| C. A list | Quickest to build | No sense of a place |

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| X1 | The week begins on Monday at midnight in the region's own time | One moment for everybody in it |
| X2 | The page isn't told that a plant is uncommon. Whoever looks closely notices | `engagement.md`, principle 1 |
| X3 | A find in the drawer shows its kind, region, park and date, and no picture of what it will be | As for bred seeds (F21) |
| X4 | Its plant counts as the first of its family: the family tree shows where it was found. What is bred from it is bred like any other | M24 |
| X5 | The herbarium counts only what the gardener has grown | F11, unchanged |
| X6 | The files for regions and populations have versions. A new one counts from the next Monday, never in the middle of a week | Nobody's plant vanishes while they choose |
| X7 | A wild plant looked at but not taken leaves no trace | Nothing to store |
| X8 | A gardener whose region isn't open yet sees that, and nothing is lost | M1, S9 |

**A matter to know about:** three finds a week are 156 a year, and twelve places hold about as many annuals in a year. Nobody can plant everything, and the drawer will fill. Seeds never spoil, so that is a choice and not a loss.

## To build, once accepted

1. **The regions and their parks:** the program that chooses parks, the files for the coast from Southern California to British Columbia, and the map's data in the API.
2. **Wild plants and finds:** the populations, tried with thousands of plants; a migration for finds (who, which region, week, plant and park, and the seed's genes); taking one; sowing it.
3. **Sightings,** with a notice for the list.
4. **The mark for being there** (M11), last, and only if it still appeals.

**Step 1 as built, 2026-12-31.** Nine parks for each region: with 18 wild plants in parks, each has two. At first they stand at least 15 km apart, with at most three parks, three reserves, two gardens, two theme parks and one each of the rest; where that gives fewer than nine, they may stand closer and repeat. 64 regions are open from San Diego to northern British Columbia, and inland as far as Fresno, Bend and Lytton. Left closed for now are Haida Gwaii (one park listed, and its middle is at sea) and five stretches of coast and mountains with no settlement to name them after. Three places were struck out by hand: a private home, a theme park that closed in the 1970s, and an inn.

**Step 2 as built, 2026-12-31.** Migration 0029. About 40 of 100 wild plants grow in the open country, and the rest are shared out evenly among the parks. Details that the decisions left open:

- **Uncommon:** 4 in 10 uncommon plants carry one copy of a first step, and 6 in 10 show another colour, petal form, leaf form or glands. A first step is one of six rare traits.
- **Regions differ** by a factor of at most 2 up or down for each kind and each gene, and by 15% in height.
- **A park's own kind** makes up 4 in 10 of its plants, besides those that come by chance.
- **Seasons:** in spring about a third of the wild plants flower, in summer six in ten, in autumn a quarter, and in winter one in ten. Winterwake and Goldenbough sleep in winter only where the coldest month is cold enough for that, so not in Southern California.
- **The region's seasons** are in its file, and so is the mean of its coldest month (NASA POWER, 2017 to 2026).
- **Tried** with about 15,000 plants, in every region and season, as a test: none shows a hidden trait.

**Step 3 as built, 2026-12-31.** Migration 0030. Details that the decisions left open:

- A sighting lasts from a Monday to the Monday two weeks later, in the region's own time. The Monday lies between the 2nd and the 10th week of the season, for Winterwake between the 9th and the 11th, and differs from year to year and from region to region.
- It is in one of the region's parks, reserves, gardens or glades. Zoos and theme parks are used only where there is none of those.
- Its plants are common ones, and show what their kind shows on the shelf.
- It is noted in the journal with or without words, and belongs to no plant. The note can be changed and removed at any time.
- The notice is of the lowest level, in a category of its own, and never goes to a device, whatever the gardener chose for devices.

The front end gets a request for step 1 (0017), another for step 2 (0018) and one for step 3 (0019). The migration needs Colin's go-ahead for the real database.

## One-person test

Pass. Nothing runs in the background. What comes back is running the program for each new region. Wikidata is asked only then, so nothing stops when it does, and its data is free of conditions (CC0).

## Recommendation

**1B, 2B, 3B, 4B (with C for a second region), 5B, 6B, 7B**, with X1 to X8.

## Decision

**Accepted by Colin, 2026-12-31: 1C, 2B, 3B, 4C, 5B, 6B, 7B**, with X1 to X8.
