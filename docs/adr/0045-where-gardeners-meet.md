# 0045. Where gardeners meet (Phase 4)

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-31: 1B, 2B, 3D, 4C, 5D with more pollen from the gardener's own garden than from others, 6A, 7B with the finder's name first, 8A, S1 to S9 with a private notice of visitors in S5. Nothing is built until the spec that follows is approved

The first choices for Phase 4: who it is for, which parts it has and in what order. Each part gets its own short design later, with its own choices. `PLAN.md` asks for this re-scoping, because Phases 4 and 5 are where one person could be overrun.

## Context

### Settled already, and not asked again

| What | Where |
| --- | --- |
| One arboretum for each region. Gardeners take part only in their own, and a visit elsewhere is read-only | `ARCHITECTURE.md` |
| Wild flora is worked out on view and stored only when collected. Hotspots come from parks, gardens, reserves and resorts, never from population. Three finds a week each, the same everywhere. Collecting one takes nothing from anybody | ADR 0018 |
| Better odds never mean more mutations | ADR 0018 |
| Giving seeds has no trading, price or request. Sightings always return | `spec/engagement.md`, E7 and E8 |
| In their own garden only the owner names a cross. In places nobody owns the finder may suggest a name, and a community poll settles it | ADR 0036, W15 |
| The page never gets genes that don't show. Genome text is never shown to gardeners | ADR 0023, 0039 |
| A gardener's hexagon is never shown to others | ADR 0029 |

Only ideas so far: living parks (W13), pollen from outside (W16), planting from a shared code (W6). What sightings are and where gifts may go are open too.

### What makes this phase different

- **There is one gardener.** Parks, finds, sightings and pollen from the wild are worth having for one. Visits, gifts and polls need others.
- **Nearly everything in the database already belongs to a gardener.** Sign-in doesn't: there is one password, and the program looks for the one gardener when it starts. Accounts are a change of the host, not of the plants.
- **The host isn't ready for guests.** The separate PC isn't set up, and no restore of the real database has been tested (SPEC §9, U1 and K3).
- **Other people bring duties.** Their plants depend on this computer, their names are personal data, and they may want to leave.

## Decision 1: who can join

| Option | For | Against |
| --- | --- | --- |
| A. Nobody yet, only the parts for one gardener | Least to build and no duties | Nobody meets |
| **B. People Colin invites, perhaps up to ten (recommended)** | Everybody is known, so there is nothing to moderate. No email needed: a link invites, and a new link replaces a lost password. Can stay private behind Tailscale | Each guest needs the Tailscale app and an account there. Few people in any one region |
| C. Anybody can sign up | The liveliest | Moderation, email (G10), attacks from the whole internet, privacy duties to strangers. The free weather service reaches its limit at about 250 hexagons and is for non-commercial use (W18). Fails the one-person test |

With B, Tailscale can share just the one computer, which doesn't count towards the users of the plan ([inviting and sharing](https://tailscale.com/docs/reference/inviting-vs-sharing.md)). The guest's email address is then shown to Colin, and the computer's network addresses to the guest ([sharing](https://tailscale.com/docs/features/sharing.md)). Only the page's port may be open to them, never the database's. This hasn't been tried. B can grow into C later; the reverse would mean turning people away.

## Decision 2: how large a region is (W1)

Regions are put together from today's hexagons of about 45 km. Worked out with the H3 library:

| Option | Across | In one region | For | Against |
| --- | --- | --- | --- | --- |
| A. Size 4, as today | 45 km | Not even Seattle and Tacoma | Nothing new | Nearly everybody is alone. It would tell others roughly where somebody lives |
| **B. Size 3 (recommended)** | 120 km | Seattle and Tacoma, not Portland | Feels like one landscape. Room for 3 to 12 parks. Says little about where anybody lives | A friend in the next city is outside |
| C. Size 2 | 320 km | Seattle and Tacoma, still not Portland. Not London and Oxford either | A few more people together | Coast, mountains and desert in one region, and a border still falls somewhere |

No size brings scattered friends together, so Decision 3 matters more. Empty regions aren't merged: they have wild flora too (ADR 0018), and nothing has to be counted.

## Decision 3: gardeners who live in different regions

| Option | For | Against |
| --- | --- | --- |
| A. They don't meet until Phase 5 | Nothing changes | Among a few friends, most would see nobody |
| **B. They can visit each other's gardens now, and only look. Giving seeds stays within a region** | Keeps every settled rule. Only the read-only visit, planned for Phase 5, comes sooner | A friend far away can't be given seed until travellers come |
| C. As B, and seeds can be sent anywhere | Gifts reach every friend | Changes a settled decision: seed travels only with its gardener. Takes away much of what travellers are for |
| **D. As B, and seeds a gardener bred can be sent to any friend. Wild finds are given only within their region (added after Colin's question, recommended)** | Gifts reach every friend, and each is the giver's own work. A region's wild plants still need a traveller | Also changes the settled decision, though less than C. One more rule to explain |

B was recommended first. Colin asked whether gifts to friends would still be possible. With a few invited friends, B would often leave nobody to give to, so D is recommended now. Offspring of a wild find count as bred.

*Changed 2027-01-01 (Colin; ADR 0048, 5D): wild finds and seasonal seeds can be given to any friend too, so that those who can't travel get seeds from those who do.*

## Decision 4: what grows wild

ADR 0018 wanted hotspots judged again here. Its plan holds: nothing runs in the background, and it works for a single gardener. What is new is Colin's idea of a living park (W13). Since Phase 3 the program can already run one: a garden that looks after itself, without an owner.

| Option | For | Against |
| --- | --- | --- |
| A. Finds only, as in ADR 0018 | The least work | Parks are scenery. Nothing there can be tended, and no new cross arises there |
| B. A living park in each region, no finds | Truly alive. Gardeners can tend it together | It may look bare: a garden of eight places left alone in Seattle has about one plant in August and in winter (ADR 0044). Too few seeds for everybody |
| **C. Finds first. One living park in each region as the last part, if it still appeals then (recommended)** | Each does what it is good at. The park gets its own simulation first | Two kinds of wild plants to explain |
| D. Neither | Smallest phase | A gardener alone gets nothing from Phase 4 |

For the park, Colin's thought of taking only the surplus is kept: a seed can be taken only from a pod that has more than the park needs, and everybody may water. Cuttings stay out, as they don't exist.

How the two would play:

- **Finds.** The region's map shows wild plants, with more of them in the parks. They change with the week and the season, and everybody in the region sees the same ones. A gardener looks around and takes up to three seeds a week home. The plants themselves are pictures: they aren't tended and don't grow. They cost nothing while nobody looks.
- **The living park.** One real garden in the region that nobody owns. Its plants grow, seed themselves and die by the same rules as at home. Everybody in the region can water it and take surplus seed. Insects make crosses there that nobody has planned, and those are the ones to find and name.

The park comes last because it has to be simulated first, needs rules for several people tending one garden, and is best with others around.

## Decision 5: pollen from outside the garden (W16)

Insects fly only between a garden's own plants today.

| Option | For | Against |
| --- | --- | --- |
| A. None until the wind of Phase 5 | Nothing to build | Colin's mystery crosses wait |
| **B. Now and then from wild plants of the region (recommended)** | Works for one gardener. An unknown parent can be identified once its kind has been grown or seen in a park. No other garden has to be worked out | Seeds and crosses need a parent that is no plant in the database, so a migration |
| C. From other gardeners' plants | Gardens truly touch | Two gardens have to be brought to the same hour together, which has blocked the database before. A neighbour's hidden genes arrive unasked |
| D. Both | The most surprises | Both costs |

**What C, and so D, costs.** None of it is money.

- *To build:* when one garden is opened, its neighbours have to be worked out to the same hour first, because their flowers decide what the insects carry. A garden of eight places takes about a second for each year it was left. Several gardens also have to be saved without blocking each other.
- *To keep up:* a fault in one garden could hold up the others, and every later change to the insects has to be tested for a whole region.
- *For the gardeners:* a neighbour's pollen can carry hidden genes, and would show that the neighbour has such a plant, even in a closed garden.

A cheaper form: each garden writes down once a day what is in flower, and insects elsewhere use that list the day after. Gardens that are behind would still have to be caught up first. If D is chosen, wild pollen is built first and pollen between open gardens is a step of its own after it.

**Colin chose D, 2026-12-31**, with two conditions: other gardens must not be the insects' only source of pollen, and the gardener's own garden counts for more than they do. So there are four sources. Shares to start from, to be tuned by simulation in part 4:

| Where the pollen comes from | Share of insects' visits | Today |
| --- | --- | --- |
| The same plant | 50% | 50% |
| Other plants of the same garden | 25% | 50% |
| Open gardens of the same region | 15% | – |
| Wild plants of the region | 10% | – |

- Colin set the shares of the two kinds of garden. The half that is a plant's own pollen stays, as ADR 0036 (4B) settled it, because lines that come true depend on it.
- The shares are for each source, so many neighbours don't crowd out the garden's own plants. A source with nothing in flower leaves its share to the others. With no neighbours and nothing wild in flower, a garden works as today.
- Only open gardens give and get pollen from each other. A closed garden keeps its plants to itself.
- Breeding outdoors gets less predictable. The greenhouse stays free of insects, and pollination by hand stays as it is.
- Insects keep to one region. Pollen between regions is for the wind of Phase 5.

## Decision 6: giving seeds, and shared codes (W6)

| Option | For | Against |
| --- | --- | --- |
| **A. A gardener gives a seed from the drawer, and then no longer has it. Codes are never planted (recommended)** | A gift is one real seed. Nothing multiplies, so it needn't count against the three finds | The other person has to have joined |
| B. As A, and a code can be planted in the same region | Easy to pass on | A code can be copied without end, and holds every hidden gene |
| C. Codes only | No gifts to build | As B, and it isn't giving |

A closes W6. Codes stay a tool for designing plants.

## Decision 7: official names for crosses in parks (W15)

That a poll decides is Colin's and stays. The question is when.

Colin, 2026-12-31: **the finder is credited and gets to name the cross first, and the poll determines the final name.** Read as: the finder's name is used at once, marked as proposed, and stands first on the ballot; the finder stays credited whatever name wins.

A poll among three people says little, and unknown crosses arise only once there is a living park.

| Option | For | Against |
| --- | --- | --- |
| A. Build the poll with the first visits | Ready early | Nothing to vote on, and hardly anybody to vote |
| **B. With the living park, and open only while at least five gardeners are active. Before that the finder's name is used as proposed (recommended)** | No name is settled by two people | The first names stay proposed for a while |
| C. The finder's name counts, without a poll | Simple | Against Colin's idea |

## Decision 8: the order

| Option | For | Against |
| --- | --- | --- |
| **A. The wild first (recommended):** (1) the region, its parks, finds and sightings; (2) gardeners, invitations and visits; (3) giving seeds and following a garden; (4) pollen from the wild, and then between open gardens as a step of its own; (5) a living park and names by poll | Part 1 is useful to one gardener the day it is built. Meanwhile the separate PC and a restore can be finished, which part 2 needs | Others come second |
| B. Gardeners first: 2, 3, 1, 4, 5 | The heart of the phase comes first | Waits for the separate PC. Is worth nothing until somebody has joined |
| C. As A, but the phase ends after part 3 | The smallest phase in which gardeners meet | Pollen from the wild and the living park wait for a later phase |

With A the phase can stop after any part, and what is built stays whole.

## Small rules to confirm

| # | Rule | Why |
| --- | --- | --- |
| S1 | Nobody is invited before the arboretum runs on the separate PC and a restore has worked | Their plants would depend on it |
| S2 | The gardens, lives and replays there are now stay unchanged | As in every phase |
| S3 | A garden is closed to visitors until its owner opens it | Nobody is shown by surprise |
| S4 | A visitor sees the plants and their names. Notes, guesses, care, weather, local time and the hexagon stay private | The last three would tell where somebody lives |
| S5 | The owner gets a private notice when somebody has visited (Colin, see below). No counts of visitors, no likes, no ranks | They make people look at numbers, not plants. Showy plants would win over slow or quiet ones. Among ten people a zero stings. Leaderboards were left out for the same reasons (`spec/engagement.md`) |
| S6 | Nobody's place is checked (W3). Every region gives the same three finds a week, and moving doesn't give more | A false place gains next to nothing |
| S7 | A sighting can only be looked at and noted in the journal. It is told in the list of notices, never on a device | Nobody has to hurry (E8) |
| S8 | Somebody who leaves can have their garden and personal data removed. Seeds they gave stay with whoever has them | It is theirs |
| S9 | One region is opened at a time, after its list of parks has been reviewed by hand. *Changed the same day by ADR 0046, 1C and 4C: a program chooses the parks, and several regions open at once* | ADR 0018 |

**The notice of a visitor (Colin, 2026-12-31).** Only the owner sees it. To start from:

- It names the visitor: "Dana visited your garden." One a day for each visitor at most.
- It goes to the list of notices. The owner can choose to have it on a device too, or turn it off.
- There is no total and no history of visits beyond the notices themselves, and nobody else sees that there was one.
- Guests are told when they join that owners learn of their visits, so nobody is watched without knowing.
- A visit still changes nothing in the garden or its plants. The notice is a row for the owner, which makes it the one thing a visit writes. ADR 0016 had foreseen only rows of the visitor's own, so part 2 records that as an exception.

## Left for each part's own design

- **Part 1:** whether Wikidata lists enough parks (W8). It couldn't be tested here, as this environment doesn't reach it, so it comes first. Also the stock of wild plants, which needs more kinds or varieties than today's nine founders, and what sightings there are.
- **Part 2:** whether a visitor sees a garden as it is now (ADR 0001) or as its owner last saw it. Otherwise a visitor could see a new plant's first flower before the person who bred it. Also how S8 goes with tables from which nothing may be deleted.
- **Part 3:** which news of others makes a notice.
- **Part 4:** the shares above, how gardens that are behind are caught up without blocking each other, whether an unknown parent in another garden can be identified, and what counts as knowing a kind.
- **Part 5:** how large a park must be not to look bare (simulated over years), what is surplus, how long a poll runs and how many votes it needs.
- **The front end** draws the map, parks, visits and sign-in. It gets a request for each part once that part's design is accepted.

## One-person test

1B, 2B, 3D, 4C, 5B, 6A, 7B and 8A pass, on two conditions: guests are few and invited, and regions are opened one at a time. 5D passes only with few gardens in a region, and if a garden that fails can't stop the others; part 4 has to show that before it is built. No new service runs. 1C fails. What comes back is reviewing each region's parks, and helping guests who can't get in.

## Recommendation

**1B, 2B, 3D, 4C, 5B, 6A, 7B, 8A**, with S1 to S9.

## Decision

**Accepted by Colin, 2026-12-31: 1B, 2B, 3D, 4C, 5D, 6A, 7B, 8A**, with S1 to S9. Colin's own: 5D with its weights, the finder's name first (7), and the notice of a visitor (S5). The details of that notice are proposals until the spec is approved.

## Consequences

- The Phase 4 spec is written next (`docs/spec/phase-4.md`), with acceptance criteria, and then the design of part 1.
- W1, W3 and W6 close. W13, W15 and W16 get their place, and their details wait for parts 4 and 5.
- Visits across regions move from Phase 5 to Phase 4, and so do gifts of bred seed. The row on travellers in `ARCHITECTURE.md` is amended for that. Wind, travellers and wild seed from far away stay in Phase 5.
- ADR 0026 stays: private, through Tailscale. A public address is needed only for 1C.
