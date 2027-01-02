# 0053. Names for the park's crosses, and polls

Date: 2027-01-01 · Status: **Accepted** by Colin 2027-01-01: 1B, 2A, 3B, 4B, 5B, 6B, K1 to K10

The last step of the living park, and of Phase 4. Its rules are M40 to M43 of `docs/spec/phase-4.md`. ADR 0050 settled most of it. This asks what has changed since parks go by zone (ADR 0051), and what was left open.

**Settled and not reopened:** whoever first identifies an unknown cross in a park is its finder and names it first. The name is used at once, marked as proposed. Each other gardener can suggest one. The poll lasts two weeks, the most votes win however few they are, and the finder's name stays in a tie that includes it or without votes. It begins once two gardeners are there to vote. Colin can take an unsuitable name off. In one's own garden only one's own names count.

## Decision 1: where a name counts, and who votes

Colin chose the region for both (ADR 0050, 8A and 9A). That was before parks went by zone, and ADR 0051 left this for now.

| Option | For | Against |
| --- | --- | --- |
| A. The region, as chosen | Each park has names of its own | The seven parks of a zone share four of their annuals, so the same cross comes up in several of them, each with another name. Most guests will have a region to themselves, so there is hardly ever a poll. A finder is known to live within 120 km |
| **B. The zone (recommended)** | One name in all seven parks. Two gardeners share a zone sooner than a region. It tells only the zone | Some vote on a plant that grows in a park they haven't been to. The poll shows its picture |

## Decision 2: who can identify a cross there

It has to be in flower, and its kinds known, as at home.

| Option | For | Against |
| --- | --- | --- |
| **A. Who lives in its region, and others of the zone on a day when they are there (recommended)** | The same rule as for watering. A reason to go and look | One rule to explain on another region's park |
| B. Everybody in the zone, from home | Simple | Whoever looks in most often finds everything in seven parks |

## Decision 3: who reads the finder's name

ADR 0050 said everybody. Since ADR 0051 only the zone reads names in a park's journal, because others could learn from them where somebody lives.

| Option | For | Against |
| --- | --- | --- |
| A. Everybody | The most honour | Tells every guest in which zone the finder lives |
| **B. The zone's gardeners, if the finder said yes to their name in the journal. Others read "somebody" (recommended)** | One question for both, and one rule | Less honour |

Suggestions and votes are secret in both. Afterwards the poll says how many votes each name had, and nobody's name but the finder's.

## Decision 4: when polls begin

| Option | For | Against |
| --- | --- | --- |
| A. At once, each by itself | No waiting | A notice for each, and different ends to keep in mind |
| **B. On the next Monday, all of that week together, for two weeks (recommended)** | One notice, and one evening to vote on them | A few days of waiting |

## Decision 5: seeds taken home before the name is settled

Seeds from the park, wild plants that grew from it and pollen from it all bring the name of their cross along.

| Option | For | Against |
| --- | --- | --- |
| A. They keep the name that they came with | Nothing changes at home | The same cross is called "Quiet Harbour" at home and something else in the park, for good |
| **B. They follow the park's name until it is final (recommended)** | One cross, one name | A name at home can change once or twice. Never one that the gardener gave themselves, and no gift that was passed on to somebody in another zone |

## Decision 6: what to build now

| Option | For | Against |
| --- | --- | --- |
| A. All of it | Part 5 is done | A poll that nobody can hold: there is one gardener |
| **B. Identifying and naming now, and the poll once a second gardener lives in some zone (recommended)** | Useful from the first day, also for one. Names stay marked as proposed, so nothing is lost, and the polls for them can begin later | Part 5 stays open a little |
| C. Nothing until then | Nothing to do | The park's crosses stay unidentified |

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| K1 | The same cross is one with the same parents, whichever of the two bore the seed, back to the kinds | ADR 0036 |
| K2 | The finder can choose a name, or leave the made-up one. Until the poll begins they can change it | As at home |
| K3 | A name is free if no kind and no other cross of the zone's parks has it. What gardeners call theirs at home doesn't count | Otherwise it would tell what grows in closed gardens |
| K4 | One suggestion and one vote each. Both can be changed until the end. One can vote for one's own | Simple |
| K5 | If several gardeners had the same idea, it stands there once | One ballot, one line |
| K6 | A name that won is final. Only Colin can take it off; then the made-up name stands in, and the finder stays the finder | M42 |
| K7 | Whoever moves to another zone keeps what they have found, and votes where they live now | Simple |
| K8 | If somebody leaves, their vote in a running poll goes, and their suggestion stays without a name. They become "somebody" as finder. The names they gave stay | R13 |
| K9 | The journal tells who identified a cross, what it is called, and how a poll ended | J10 |
| K10 | A notice, in the list only, when a poll begins and when it ends, for the zone's gardeners. None to remind them | Section 5 of the spec |

## To build, with 6B

Migration 0040 and request 0029: a table of the zone's crosses with their finder and name, identifying and naming in a park, names that reach seeds, wild plants and pollen from there, lines in the journal, and Colin's way to take a name off. The poll comes as a step of its own later.

## One-person test

No new service. What comes back by hand is taking off an unsuitable name, which should be rare among invited people.

## Accepted

**1B, 2A, 3B, 4B, 5B, 6B,** with K1 to K10 (Colin, 2027-01-01). 1B takes the place of 8A and 9A of ADR 0050.

## As built (2027-01-01), without the poll

- `dbo.zone_cross` (migration 0040) has one row for a cross in a zone, by its two parents back to the kinds (K1). `ZoneCrosses` enters what comes up in a park as the park is looked after. If two parks had made up different names, the one entered first counts in both.
- The parks' own rows and those of the zone's gardeners in `dbo.bred_cross` copy the name, so nothing that shows a name had to change. What a gardener bred at home is never touched. A row at home follows while its gardener lives in the zone. Who lives elsewhere keeps the name that it came with.
- Once a cross is identified in a park, it is so for the zone's gardeners at home too, and tells its second parent there.
- "In flower" goes by what the gardener sees, by their own hour, so a moonflower can be identified only while it is open for them.
- After the keeper has taken a name off, the finder can't give another one. Otherwise it could come straight back. The keeper does it on the page, or with `DELETE /api/parks/crosses/{id}/name`.
- A finder who moves to another zone can still change their names until the poll.
