# Specification: Phase 4, Where Gardeners Meet

Version 1.9 · Status: **Approved** by Colin 2026-12-31 (Q1 C, Q2 B, Q3 B) · Owner: Colin

Choices behind it: `../adr/0045-where-gardeners-meet.md` and `../adr/0018-seed-seasons-and-wild-hotspots.md`. It adds to the approved specs of Phases 1 to 3 and keeps the principles in `engagement.md`. For people Colin invites, perhaps up to ten.

It is built in five parts, and the phase can stop after any of them: **(1)** the wild; **(2)** gardeners and visits; **(3)** giving seeds; **(4)** pollen from outside; **(5)** a living park and names by poll. Each part starts with a short design of its own. Where this spec says "to start from", that design may change the number.

## 0. Three questions, answered

Colin chose the recommended option of each on 2026-12-31: **Q1 C, Q2 B, Q3 B**.

### Q1. What does a visitor see?

A bred seed's first flower is its gardener's surprise. A visitor who looks at the right moment could see it first.

| Option | For | Against |
| --- | --- | --- |
| A. The garden as it is now | Simplest, and always alive | A visitor can see a first flower or a hidden trait before its gardener |
| B. The garden as its owner last saw it, with the date | Nothing is given away | The garden of somebody who is away stands still. Each plant has to be worked out back to that moment |
| **C. As it is now, but a first flower or hidden trait its owner hasn't seen yet shows as a bud, or not at all (recommended)** | Alive, and the surprise stays with its gardener | The program has to remember what each owner has seen |

### Q2. What grows wild?

There are nine kinds today, all on the seed shelf. Finds that are the same nine plants wouldn't be worth looking for.

| Option | For | Against |
| --- | --- | --- |
| A. Only the nine kinds as they are | Nothing to design | Nothing new to find |
| **B. Wild forms of the nine kinds first: other colours, heights and leaves, and some that carry a hidden piece. New kinds later, one at a time (recommended)** | Worth looking for, and they cross with the garden's plants. Made from genes that exist, so no new drawing | The list and its weights have to be reviewed by hand |
| C. New wild kinds from the start | The richest | Each needs a design, trials and perhaps drawing before part 1 can open |

### Q3. What is a seasonal sighting?

The first idea was something rare, such as an unusual bloom. Showing a hidden trait there would spoil its discovery (`engagement.md`, principle 3).

| Option | For | Against |
| --- | --- | --- |
| A. A wild plant with a hidden trait, such as one that glows | The most striking | Gives hidden traits away to everybody |
| **B. An event of the season: a meadow all in flower at once, a very old tree in blossom, the first flowers after the winter (recommended)** | Beautiful, true to the season, and gives nothing away. It returns every year | Less of a sensation |
| C. None | Less to build | Nothing that everybody in a region sees together |

## 1. Part 1: the wild

| # | Rule |
| --- | --- |
| M1 | A gardener's **region** is the H3 hexagon of size 3 that holds their own, about 120 km across. It has a name, given when it is opened. Somebody who hasn't set a place has no region, and is asked to set one |
| M2 | The **map** shows the region's outline, its parks and the wild plants. It never shows a gardener or a garden |
| M3 | A region has 3 to 12 **parks**, chosen by a program from Wikidata: real places that invite visitors, such as parks, gardens, reserves, resorts, zoos and theme parks, never private homes or sites such as burial grounds (Colin; ADR 0046, 1C). Colin can strike one out. Where there are fewer than three, made-up glades fill up |
| M4 | **Wild plants** follow from the region, the week and the place on the map, so everybody in the region sees the same ones. They change each Monday and follow the seasons at the middle of the region |
| M5 | They grow everywhere, up to twice as densely in parks. How many people live in a region never matters |
| M6 | A wild plant shows how it looks and which kind it is. Nothing tells what it hides. It can't be tended |
| M7 | A gardener can take a **find** home: one seed of a wild plant, each plant once, three a week. Finds not taken don't add up. Taking one takes nothing from others. It goes into the drawer, never spoils, and remembers the region, park and date |
| M8 | One find in 10 is uncommon, and in parks 15 in 100. Each park has a plant that is more common there, which also grows elsewhere in the region. Mutations are as rare as anywhere. Each region has its own shares of colours, forms and heights, within limits (Colin; ADR 0046, 4C). Seven regions, one in the middle and six around it, are a **zone**. Each zone is home to four of the seven annuals, and the others are rare guests there (Colin; ADR 0050, 11B) |
| M9 | **Sightings:** as Q3. Each lasts about two weeks and returns every year. It can be looked at and noted in the journal, not taken. It stands in the list of notices, and never goes to a device |
| M10 | A change of place counts at once for the region. Finds already taken that week still count |
| M11 | **Gathered in person:** if the gardener allows it, the device compares its position with the park and sends only that it is there. The find then has a small mark that only its gardener sees, and nothing else. Built last, and can be left out |

## 2. Part 2: gardeners and visits

Nobody is invited before the arboretum runs on the separate PC and a restore has worked.

| # | Rule |
| --- | --- |
| M12 | Colin makes an **invitation**: a link that works once, for seven days. The guest chooses a name and a password. A new link replaces a lost password, so no email is needed |
| M13 | Everybody has a garden of their own with the same twelve places, shelf and rules. Colin's garden goes on unchanged |
| M14 | A garden is **closed** until its owner opens it, and can be closed again at once. Only people who have joined can visit |
| M15 | A **visit** is for looking, in any region. A visitor can't change anything |
| M16 | A visitor sees the plants, their names, their kind or cross, and the soil as drawn. Notes, journals, guesses, care, needs, past plants, weather, local time and the hexagon stay private |
| M17 | What a visitor sees of a plant: as Q1 |
| M18 | The owner gets a **private notice** that somebody visited, with their name, at most one a day for each visitor. It is in the list; the owner can also have it on a device, or turn it off. Nobody else sees it, and there is no total. Guests are told this when they join |
| M19 | No likes, no counts, no ranks |
| M20 | Somebody who **leaves** can have their garden, notes and personal data removed. Seeds they gave stay with whoever has them, without the giver's name |
| M21 | Colin can end a guest's access. Guests are told that whoever runs the computer could read what is stored there |
| M22 | A fault in one garden doesn't stop the others |

## 3. Part 3: giving seeds

| # | Rule |
| --- | --- |
| M23 | A gardener can **give** a seed from the drawer to somebody who has joined and who has switched on that others can give them seeds (ADR 0048, 4C). It leaves the giver's drawer and is in the other's at once, with a notice. It can't be taken back |
| M24 | Any seed can go to anybody, in any region: bred, found in the wild or of a season (Colin, 2027-01-01; ADR 0048, 5D). A find's label keeps where it was found |
| M25 | A gift says who gave it, its parents and how they looked, its generation and date. Nothing hints at what it hides, and the giver isn't shown more than they knew |
| M26 | It keeps the name of its cross and variety, with who named it. In their own garden the new owner names what they breed from it |
| M27 | There is no asking, trading or price, and no count of what was given. A gift doesn't count as a find |
| M28 | A gardener can **follow** an open garden, and its owner is told once. News are a first flower and a newly named variety, in the list only unless the follower chooses a device. A first flower is told only after its owner has seen it. Closing the garden ends the news |
| M29 | Codes of plants are never planted |
| M29a | When a plant from a gift first flowers, its owner can show it to the giver with one tap, once. Nothing tells the giver that they could (ADR 0048, 7B) |
| M29b | A seed in the drawer can be let go. After a question it is gone (ADR 0048, 8B) |

## 4. Part 4: pollen from outside

Only for insects, and only outdoors. Its design comes with a simulation.

| # | Rule |
| --- | --- |
| M30 | Insects bring pollen from four sources. To start from: the same plant 50%, other plants of the garden 25%, open gardens of the region 15%, wild plants of the region 10%. A source with nothing in flower leaves its share to the others, in proportion (ADR 0049, 1A) |
| M31 | Wild pollen is built first. Pollen between gardens follows once two gardeners share a region (ADR 0049, 4B). Until then the living park takes that share, and its pollen reaches every garden outdoors in the region (ADR 0050, 7B) |
| M32 | Only open gardens give and get pollen from each other, and only if both gardeners switched that on. The switch says that neighbours can find out that one lives nearby, and is off until chosen (ADR 0049, 6B). Only what can be crossed gives a pod, as today |
| M33 | The parent from outside stays unknown until the gardener identifies the cross in flower **and** knows that kind, by having grown it or having seen it in the wild, a park or another garden. Before that, the page says only that the pollen came from outside |
| M34 | For a plant of another garden, identifying names its kind or cross and the garden, unless that has closed since. The other gardener is then told once. Nothing tells of hidden genes (ADR 0049, 7B) |
| M35 | A garden comes out the same whoever looks, and whenever. It starts in the hour in which the program first runs with it; no pod from before changes |
| M36 | The greenhouse and pollination by hand stay as they are |

## 5. Part 5: a living park and names by poll

Can be left out if it no longer appeals. Its design starts with simulated years, to find how large it must be not to look bare.

| # | Rule |
| --- | --- |
| M37 | A region can have one **living park**: a garden outdoors that nobody owns, with plants that grow, seed themselves and die by the same rules as at home. It has 32 places in four beds, two of them on a stream, and begins with the first gardener of its zone, together with the zone's other parks (ADR 0050; ADR 0051, 4B) |
| M38 | Everybody in the region can water there, one bed at a time. So can gardeners of its zone on a day on which they say they are there (Colin; ADR 0051, 3D). The journal names those who allow it, for the zone and by the week, and only the zone's gardeners read the names. Nobody can cut, move or take out a plant. People from other regions can look |
| M39 | Of each ripe pod one seed stays. The others can be taken, and count as finds |
| M40 | Insects cross its plants. Whoever first **identifies** an unknown cross there is credited for good, and names it first. That name is used at once in all parks of the zone, marked as proposed. Who lives in the park's region can identify there, and others of the zone on a day when they are there (Colin; ADR 0053, 1B and 2A) |
| M41 | A **poll** among the zone's gardeners settles the final name. The finder's name stands first, and others can suggest one each. It ends after two weeks, and the most votes win. In a tie, or without votes, the finder's name stays. It begins on a Monday, once the zone has two gardeners (Colin; ADR 0050, 8A and 9A, and ADR 0053, 1B and 4B) |
| M42 | A name that won is final. Polls are told in the list of notices, several in one. Colin can take an unsuitable name off at any time; the made-up name then stands in |
| M43 | Names in a gardener's own garden are only theirs to give, as now |
| M44 | In spring and from late summer on, one wild plant a week in each region grew from a seed that a migratory bird brought from another zone: from the south in spring, from the north in autumn. The page says from around which region. Never from a garden (Colin; ADR 0052) |

### What a cared-for park gives back

Colin, 2026-12-31: consider how a living park may benefit its region, so that people are drawn to visit and care for it. **Colin chose A to D together, the same day.** Part 5's design works out the numbers. ADR 0050 did: crosses spread into the wild too (6C), and the park's pollen reaches every garden in the region, not only open ones (7B). What limited the answer: no speed-ups and no rewards for opening the page (`engagement.md`), the same number of finds in every region, and mutations as rare as anywhere (ADR 0018).

| Option | For | Against |
| --- | --- | --- |
| **A. The park itself: watered in dry weeks, it flowers more, bears more crosses to find and name, and has more seed to spare (recommended)** | Follows from the rules there are. Care can be seen | Helps mostly those who visit |
| **B. It spreads: what thrives in the park turns up among the region's wild plants in later weeks (recommended)** | The whole region slowly takes on the character of its park. Everybody gains, and the number of finds stays the same | The wild plants then depend on the park's past, which has to be kept |
| **C. It feeds the insects: while the park is in flower, its pollen reaches the region's open gardens, within the 15% of M30 (recommended)** | The park's rare lines can turn up at home. Little to build after part 4 | Luck, not a reward for one's own care |
| **D. A park journal: what flowered, what was found and by whom, and who cared for it, by name and without numbers (recommended)** | People see that they look after it together | Names are seen by the region, so each can choose to stay out |
| E. Seed from the park on top of the three finds | The strongest pull | Regions with a good park and few people get more than others, against ADR 0018 |
| F. Gardens of the region grow or flower better | Felt by everybody | A speed-up, which was left out on purpose. Regions without a park would be worse off |

Two rules come with them. A park that nobody visits keeps going more plainly and never fails, so nobody is to blame and nobody has to come. And in a dry spell the region gets one notice, in the list only, that the park could use water. The simulation of part 5 has to show that care makes a difference that can be seen, and that a park without it lives on.

## 6. What doesn't change

- The lives, replays and seeds there are when a part comes.
- The plant core knows nothing of gardeners, regions or parks.
- Hidden traits stay hidden, in finds, visits, gifts and polls.
- A hexagon is never shown to others, and coordinates are never stored.
- Being away is never punished.

**Left out:** signing up without an invitation, email, messages between gardeners, trading, cuttings, and, for Phase 5, travellers, wind and weather that carries pollen across regions.

## 7. Acceptance criteria

| # | Criterion | Proof |
| --- | --- | --- |
| Z1 | The first real plant's life and replay are unchanged by each part | Test, and tried on a copy of the real database |
| Z2 | Two gardeners in a region see the same wild plants in the same week, and nobody can take more than three finds, also by tapping twice or changing place | Test |
| Z3 | A region with few real parks has no fewer wild plants than the least that is allowed | Test over many regions |
| Z4 | Nothing the page receives gives away a hidden gene or another gardener's hexagon, place, weather or local time | Test of every answer that tells of somebody else or of wild plants |
| Z5 | No request lets a gardener change or read another's private things | Test that tries every request as another gardener |
| Z6 | A visit changes nothing in the garden or its plants | Test that compares the database before and after, but for the notice |
| Z7 | A given seed is in exactly one drawer, also when the connection drops or two taps come at once | Test |
| Z8 | Gardens of a region come out the same however often and in whichever order they are looked at, with pollen from outside | Random-schedule test |
| Z9 | Ten gardens in one region open within 2 seconds each after a month away, and never block each other | Test against SQL Server |
| Z10 | The shares of pollen match M30 over many simulated seasons | Simulation |
| Z11 | Somebody who has left is in no answer and no table by name | Test |
| Z12 | A guest joins, opens a garden and visits another on their own phone | Tried by Colin and a guest |
| Z13 | Every part works by keyboard, at phone size and with a screen reader's rules | As in Phase 1 |

## 8. Build order

1. **The wild.** First a look at whether Wikidata lists enough parks (W8), and the list of wild forms. Then the region's map and finds, sightings, and last the mark for being there.
2. **Gardeners and visits.** Needs the separate PC, a tested restore, and a try of sharing the computer through Tailscale. Then accounts, invitations, open gardens, visits and the notice.
3. **Giving seeds,** then following.
4. **Pollen from outside.** The simulation first, then wild pollen, then between gardens.
5. **The living park.** The simulation first, then the park, then names and polls.

Each migration needs Colin's go-ahead for the real database. The front end gets a request for each part once its design is accepted.

## Spec changelog

| Version | Date | Change |
| --- | --- | --- |
| 1.7 | 2027-01-01 | ADR 0051 accepted: M37 (parks begin by zone) and M38 (care on a journey, and names in the journal) |
| 1.8 | 2027-01-01 | ADR 0052 accepted: M44, birds that bring seeds from other zones |
| 1.9 | 2027-01-01 | ADR 0053 accepted: M40 and M41, names and polls by zone |
| 1.6 | 2027-01-01 | ADR 0050 accepted: M31 (the park's pollen), M37 to M41 (the park's size, watering and seed, and polls within the region that end by themselves) and M8 (zones) |
| 1.5 | 2027-01-01 | ADR 0049 accepted: M30 (shares in proportion), M31 (when gardens are joined), M32 (a switch for it) and M34 (the other gardener is told) |
| 1.4 | 2027-01-01 | ADR 0048 accepted: M23 (a switch for taking gifts), M29a (showing a first flower to the giver) and M29b (letting a seed go) |
| 1.3 | 2027-01-01 | M24: wild finds and seasonal seeds can be given in any region too (Colin; ADR 0048, 5D) |
| 1.2 | 2026-12-31 | M3: a program chooses the parks, and theme parks count. M8: regions differ (Colin; ADR 0046) |
| 1.1 | 2026-12-31 | Section 5: a cared-for park flowers more, spreads into the region's wild plants, feeds the insects and has a journal (Colin: A to D) |
| 1.0 | 2026-12-31 | Approved by Colin with Q1 C, Q2 B and Q3 B. Open for part 5: what a cared-for park gives back (Colin's question) |
| 0.1 | 2026-12-31 | First draft |
