# 0051. What the living park gives back

Date: 2027-01-01 · Status: **Proposed**

Step 2 of the living park. ADR 0050 settled what it gives: up to four of the region's wild plants each week are children of the park's, crosses too (6C); its pollen reaches every garden outdoors in the region (7B); and a journal says what happened there, with names only of those who said yes (10B). This asks what that leaves open.

## What was tried

Parks were lived through for four years (from 2017, the first not counted) in the real weather of Seattle and Los Angeles, watered about once a week, four of each sort. In half of them the park's children grew in the wild and blew back into the park like other wild seeds.

| | Seattle | Los Angeles |
| --- | --- | --- |
| Children in the wild each week | 4 from May to November, 2 in December, none from January to April | 4 all year |
| How many of them are crosses | About half | About three quarters |
| Share of the seeds that blow in that are the park's own children | 8% | 15% |
| Crosses among the park's living plants in the last year, without and with children in the wild | 14% and 18% | 37% and 36% |

- **The circle does no harm.** The park doesn't fill with its own children, and about as many kinds live in it (Seattle 5.4 without and 5.5 with, Los Angeles 6.0 and 5.3). Here all four children could be crosses, more than is recommended below.
- **In Seattle the park falls silent in winter,** and so does what it gives. That fits the season.
- **In a mild region most children would be crosses,** and after some years a third of the park's plants have three or more kinds among their forebears.

## Decision 1: how many of the four children can be crosses

| Option | For | Against |
| --- | --- | --- |
| A. As many as come | The truest picture of the park | In Los Angeles three of four. Most can't be identified yet, so the wild fills with riddles that can only be solved in the park |
| **B. At most two of the four (recommended)** | Both can be met each week: a kind with the park's own colours, and a cross to wonder about | The program chooses a little |
| C. At most one | A cross in the wild stays special | Little is left of 6C |

If there aren't enough others, there are fewer than four children.

## Decision 2: what the journal says about care

The journal can show when somebody is at home with the program, if it says too much.

| Option | For | Against |
| --- | --- | --- |
| A. Each watering, with its day | The most to read | Tells who looked in on which day, and who didn't |
| **B. Once a week: "Ada, Ben and somebody else watered the park this week", in the order of the alphabet, without how often or when (recommended)** | People see that they look after it together, and nobody is compared | Whoever waters today sees their name among others only |
| C. Nothing | Nothing to compare or to find out | Nobody sees that others care too |

## Decision 3: who reads the names

Everybody can look at every park, and its journal tells that whoever waters there lives within about 120 km.

| Option | For | Against |
| --- | --- | --- |
| A. Everybody who looks | The same page for all | A guest in Vancouver learns in which region Ada lives |
| **B. Only the gardeners of the region. Others read "somebody" (recommended)** | Neighbours see each other, and nobody else learns where one lives | Two forms of the page |

The question of 10B then says: "Show your name in the park's journal? The gardeners of your region will see that you live nearby."

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| J1 | The children of a week are settled when the week begins, and don't change any more. A park that begins in the middle of a week has its first ones on the next Monday | No week that somebody has seen changes |
| J2 | They take the place of other wild plants, so there are as many as before, and as many finds | ADR 0018 |
| J3 | At most one child of each parent in a week. Its parent bore a ripe pod in the four weeks before. The child is a seed of its own, so the park loses none | More to see, and watering always helps |
| J4 | It is as far on in the season as the kind that bore it | There is no calendar for crosses |
| J5 | The page of such a wild plant says "its seed came from the living park". Nothing says whether it is uncommon | X2 |
| J6 | Insects carry the park's pollen from the plants that were in flower the day before. It starts in the hour in which the program first runs with it, and no earlier pod changes | ADR 0049, 5B and P1 |
| J7 | The park takes 15% of the insects' visits. With nothing in flower, its share goes to the others | M30 |
| J8 | Until it is identified, the page says only that the pollen came from outside. Afterwards "from Seattle's living park". The label of a gift says "from a living park", without the region | P3, P6 |
| J9 | Identifying needs the kind to be known, as now. If the pollen was from a cross in the park, that cross keeps its name from there | M33, P10 |
| J10 | The journal has: the sowing, the first time a kind or cross flowers there, a hidden trait seen for the first time, a dry spell and its end, and the care of the week. It doesn't list deaths | Nobody is to blame |
| J11 | What grew stays in the journal for good. Care stands there for a year and is then deleted | Nobody needs to know it for longer |
| J12 | Whoever changes their mind about their name changes it for all lines, earlier ones too. When somebody leaves, they become "somebody" | R13 |
| J13 | No new notice | The list is for what needs somebody |

## To build

Migration 0038 and request 0027, with a go-ahead of their own.

- The week's children, kept for good in a table, because finds and pods point to them. `WildFlora` learns that a wild plant can come from there, and everything that reads a wild plant or a find learns that it can be a cross.
- A list a day of what is in flower in the park. The gardens of the region read yesterday's, so a park is brought up to date before them and never waits for one. A list that isn't needed any more is deleted.
- `Insects` gets a fourth source.
- The journal, worked out from what the park's plants did and from `dbo.park_watering`, and the gardener's answer about their name.
- Tests: a garden and the wild come out the same whoever looks first; no earlier pod or week changes; no name for somebody from elsewhere or for somebody who hasn't said yes; crosses in every page that shows a wild plant or a find; ten gardens and a park at once; somebody who leaves.

## One-person test

- No new service, dependency or by-hand work.
- The riskiest part is that a wild plant can be a cross, because many pages expect a kind. Gifts and wild pollen went the same way before.
- For the first time a garden depends on something outside it that lives on. That is why the lists are settled and never change.

## Recommended

**1B, 2B, 3B**, with J1 to J13.
