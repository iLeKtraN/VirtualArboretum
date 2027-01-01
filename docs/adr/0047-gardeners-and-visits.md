# 0047. Gardeners and visits (Phase 4, part 2)

Date: 2026-12-31 · Status: **Accepted** by Colin 2027-01-01: 1A, 2A, 3B, 4B, 5A, 6B, Y1 to Y15 (Y8 is Colin's own)

How guests join, have a garden of their own, visit each other and leave. The rules are M12 to M22 of `docs/spec/phase-4.md`, which is approved. This asks what they leave open.

Settled and not reopened: people Colin invites, about ten; reached privately through Tailscale; a name and a password, no email; gardens closed until opened; a visit only looks; the owner alone is told of it; a visitor sees a plant as it is now, but not a first flower or hidden trait that the owner hasn't seen. **Nobody is invited before the arboretum runs on the separate PC and a restore has worked.** The code can be built and merged before that.

## What was looked up

On 2026-12-31, in Tailscale's own documentation unless said otherwise. None of it has been tried yet.

- One computer can be [shared](https://tailscale.com/docs/features/sharing) with somebody who has a Tailscale account of their own, on every plan. They see only that computer. It can't start a connection to them. Sharing can be revoked at once.
- Guests can be held to one port with an access rule (`autogroup:shared`). Without one, a rule that allows "everybody" includes them, so **the database's port would be open to them too**.
- The https address of `tailscale serve` [works for people a computer is shared with](https://tailscale.com/docs/features/tailscale-serve). Serve also tells the program who they are in Tailscale.
- Accepting shows the guest's email address and picture to whoever shared it. The documentation doesn't say that such guests count toward the 6 users of the free plan, nor that they don't.
- British Columbia [stopped changing its clocks](https://www2.gov.bc.ca/gov/content/governments/celebrating-british-columbia/daylight-saving-time) in 2026. From November to March it is an hour ahead of Washington and California, so even guests along one coast have two times of day.

## Decision 1: how the program knows what an owner has seen

A visitor must not see a first flower or a hidden trait before the owner does (Q1 C). Today nothing notes what the gardener has looked at.

| Option | For | Against |
| --- | --- | --- |
| **A. One moment for each garden: when its owner last had it on the screen. What began after that is held back (recommended)** | One value. The garden's page shows every plant at once, so it is nearly always right | An owner who looks at the garden in a hurry "has seen" everything in it |
| B. A moment for each plant, when its own page was opened | Closer to having really looked | Somebody who only ever looks at the whole garden would hide flowers from visitors for weeks |
| C. The owner ticks off each surprise | Certain | A chore |

With A, a page left open in the background doesn't count: the front end says when the garden is really on the screen. Nor does a notice on a phone count.

A flower held back is drawn as a bud without its colour. A hidden trait or a mutated branch held back isn't sent at all, neither in the looks nor in the genes. What shows only in the dark, such as glowing leaves, counts as seen once the owner has had the garden on the screen in the dark. That is a second moment to keep, and without it a visitor at night (Y8) could be first.

## Decision 2: how a visitor finds a garden

| Option | For | Against |
| --- | --- | --- |
| **A. A list of the gardeners whose gardens are open, by name, in alphabetical order (recommended)** | One tap. Shows nothing but a name. No order that could be read as a rank | One doesn't see where a garden is |
| B. As A, with the name of each garden's region | Nice to know, and tells with whom one shares a region | Tells where somebody lives to within about 120 km, and the spec keeps a place private (Z4) |
| C. No list: the owner gives a link to whom they like | The most private | Links to send and to lose. Among ten invited people it protects little |

A closed garden isn't in the list, and nobody is told that it exists or was closed. Part 3 will need to say who shares a region, for wild finds, and can ask again then.

## Decision 3: what happens to a garden while somebody visits

A plant is saved as it was at some earlier moment and brought up to now when its owner looks. A visit must change nothing (M15, Z6).

| Option | For | Against |
| --- | --- | --- |
| A. A visit brings the garden up to date and saves it, as its owner's look does | No new code. Looking never changes how a life goes | A visit writes in somebody else's garden, against a guard rail of the architecture, and can make its owner wait |
| **B. The program works out the last hours for the visitor in memory and saves nothing (recommended)** | Changes nothing and blocks nobody. Each garden is already brought up to the present day by the program itself, so little is left to work out | A second way through the same code, which a test must hold to the first |
| C. Visitors see the garden as last saved | The simplest | Can be hours or days old, and Q1 chose "now" |

If the computer was off for long and a garden is still catching up, the visitor is asked to try again in a minute.

## Decision 4: whose clock counts

One setting, `Plants:TimeZone`, now gives the time of day for everybody: in the greenhouse, for the day on which a seed can be taken, and in the words of notices ("frost at 4:00").

| Option | For | Against |
| --- | --- | --- |
| A. Keep one clock for all | Nothing to do | A guest in British Columbia reads a wrong hour all winter, and one in Europe a wrong day |
| **B. Each gardener's own clock for words and days, from the place they chose. The greenhouse keeps the one setting (recommended)** | Right wherever it is read. No plant's life changes | In a far time zone it is night in the greenhouse at the wrong hours |
| C. As B, and each new garden's greenhouse has its own clock, fixed when the garden begins | Right everywhere | The greenhouse's clock is part of how plants live, so it must be kept for each garden for good |

B is enough while everybody lives along one coast, where the greenhouse is at most an hour off. C can be added for new gardens later, without touching the old ones. Until a gardener has chosen a place, the one setting counts.

## Decision 5: where Colin invites and ends access

| Option | For | Against |
| --- | --- | --- |
| **A. A page "Guests" that only Colin has (recommended)** | Works from the phone: invite, replace a lost password, end access | One more page for the front end. Whoever gets into Colin's garden can invite too |
| B. A command on the PC | Nothing to attack from outside | A lost password waits until Colin is at the PC |

With A, making an invitation or a new link and ending access ask for Colin's password again.

## Decision 6: what is removed when somebody leaves

Several tables refuse every change and deletion, so that a plant's past can't be altered: care, events, where a plant stood, its days, guesses. M20 says garden, notes and personal data go. This is what ADR 0045 left open.

| Option | For | Against |
| --- | --- | --- |
| A. Remove the name, password, notes, plants' names and devices. The plants stay in the database without an owner | Simple, and no table needs an exception | Not really gone: the rows still hold the hexagon they lived in, and the hours at which they watered |
| **B. Remove everything, through one procedure in the database that alone may pass those locks (recommended)** | Does what M20 says. Every other change stays refused | The one piece of code that can destroy a garden, so it needs the most careful tests |
| C. Keep everything and only close the garden | Nothing to build | Breaks M20 |

With B:

- A guest's garden goes with all that hangs on it: plants, care, events, notes, guesses, crosses, seeds, finds, notices, devices, and their name in other people's notices of visits. The weather of their hexagon goes too, if nobody else lives there.
- Once seeds are given (part 3), a given seed has to bring along what it needs, so that it doesn't point back to a plant that is gone. That is part 3's to design.
- **It refuses to remove Colin's garden.**
- **Backups still hold it** for up to 14 days, and a backup that Colin keeps by hand for as long as it is kept. Guests are told. The number of a removed garden, nothing else, is also written to a small file beside the backups, and after a restore the program removes it again before it opens.

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| Y1 | Colin's garden keeps its number, plants and password. Colin chooses a name at the next sign-in. Devices have to sign in once again | M13 |
| Y2 | A name has 2 to 30 characters and is used once, whether in capitals or not. It can be changed | To know who visited |
| Y3 | A password has at least 12 characters, as now. Only its hash is kept. ASP.NET's own hasher does that, with one small table instead of the whole of ASP.NET Identity | One-person test; no new dependency |
| Y4 | An invitation is random, and the database keeps only its hash. The secret part of the link isn't sent to the server when the page opens, so it is in no log | A copied database gives no way in |
| Y5 | A wrong name and a wrong password get the same answer. Five tries a minute for each name and each address | As now, for more people |
| Y6 | Changing a password signs that person out everywhere, and nobody else. So does ending access, at once | M21 |
| Y7 | At most ten guests. An unused invitation counts | ADR 0045; the limits of the PC and of Open-Meteo (W18) |
| Y8 | A visit shows the whole garden, outdoors and greenhouse, **by the visitor's own time of day** (Colin, 2026-12-31): by day or night at the place the visitor chose, or by the one setting until they have chosen one, under a clear sky with their own sun and moon. So who comes after dark sees leaves glow, night scent and moon blooms. The owner's hour, weather and sky aren't sent | M16, Z4. Night changes only how a plant is drawn, not how it lives. A bare or sleeping plant still tells that it is winter there |
| Y9 | Seeds lying on the ground, and how full a pod is, aren't shown. Pods are, as part of the plant | M16 |
| Y10 | The notice: "Ada visited your garden", once a day for each visitor, by the owner's day. In the list; on a device only if the owner turns that on; or off, and then it isn't written at all | M18 |
| Y11 | One's own garden can be looked at as a visitor sees it, before opening it | To decide with open eyes |
| Y12 | On joining, a guest reads four things: owners are told of visits; whoever runs the computer could read what is stored; Tailscale shows their email address to Colin; backups keep things for a while after they leave | M18, M21 |
| Y13 | Somebody who leaves confirms with their password. The garden closes at once and is removed after seven days, until when signing in again undoes it | A mistake can't be undone otherwise |
| Y14 | When Colin ends a guest's access, the garden closes and stays. Colin can give access back, or remove it, with the same seven days | M21 |
| Y15 | Before inviting somebody, Colin sees to it that their region is open. The 64 open ones reach from San Diego to northern British Columbia | ADR 0046, X8 |

## To build, once accepted

Three steps, each a pull request of its own. Each migration is applied to the real database only with Colin's go-ahead.

1. **Gardeners.** Accounts, invitations, sign-in by name, the page for guests, each request bound to who is signed in, and each gardener's own clock. Migration 0031: accounts and invitations. A test tries every request of the API as another gardener (Z5), and fails when a new one is left out of it.
2. **Visits.** Opening and closing, the list, the visit, what the owner has seen, and the notice. Migration 0032. Tests Z4, Z6 and Z9.
3. **Leaving.** The procedure, the seven days, and the file beside the backups. Migration 0033. Tests: nothing of a leaver is left in any table (Z11), and nothing of anybody else has changed.

Requests 0020 to 0022 ask the front end for the pages, one with each step.

**Before the first invitation**, in this order: all three steps merged; the arboretum on the separate PC; a restore that worked; an access rule that gives guests only the page's port, tried by reaching for the database's port from a shared account; then one guest joins on their own phone (Z12).

## One-person test

- No new dependency and no service. Tailscale is there already.
- New by-hand work: an invitation and a Tailscale share for each guest, now and then a lost password, and opening a region for somebody who lives elsewhere.
- **The heaviest part is responsibility, not code.** From the first guest on, others' gardens depend on this PC and its backups.

## Decision

All as recommended, accepted by Colin 2027-01-01: 1A, 2A, 3B, 4B, 5A, 6B, with Y1 to Y15.

## Consequences

- `Gardener` in the API is no longer one for all but the one who is signed in. About 120 places use it, and the type stays, so they change little.
- The one setting `Gardener:PasswordHash` is read once more, to make Colin's account, and then no longer.
- The rule that some tables are never deleted from gets its one exception (ADR 0005, 0028, 0030, 0036, 0044).
- The notice is the one thing a visit writes, as ADR 0045 says.
