# 0023. The gardener's API

Date: 2026-12-24 · Status: **Accepted** 2026-12-24 (Colin): 1B, 2B, 3A, R1 to R7. The API is built; the page is not

The API is what the web page, and later a phone's home-screen app, uses to plant, look at and care for a plant (milestone 1.9). It has to be settled before code, because `SPEC.md` §7 is not approved yet. How the plant is drawn (§6, G5) is a separate question.

## Context

| Source | What it fixes |
| --- | --- |
| Colin, 2026-12-24 (G15) | One living plant at a time. A new seed can be planted once the plant has died. Past plants stay viewable with their history |
| ADR 0003 | Genome text is for designers and is never shown to gardeners |
| ADR 0015, 6B | The API returns a view made for the screen, never the stored state document |
| ADR 0017, 3B | What the gardener sees is brought up to the current minute, without saving that last part of an hour |
| ADR 0017, 0021 | A coming sport or hidden trait stays a surprise |
| ADR 0022 | `PlantStore` does the saving. A repeated request counts once |

## Decision 1: how the gardener signs in

| Option | For | Against |
| --- | --- | --- |
| A. No sign-in | Nothing to build | Anyone who can reach the page can water, or overwater, the plant. Safe only if the page never leaves the home network, which rules out checking on the plant from outside |
| **B. One gardener, one password (recommended)** | Safe to open from a phone anywhere. Sign-in cookies are part of ASP.NET Core, so nothing new to add. The password's hash is a setting on the server | Changing the password means changing a setting |
| C. Full accounts, with registration and password reset | Ready for other gardeners | They arrive in Phase 4. Password reset needs email, which is still open (G10) |

## Decision 2: how much the gardener is told

| Option | For | Against |
| --- | --- | --- |
| A. Only what a real plant shows: how it looks, in words such as "drooping" | The most natural | A beginner can't tell thirsty from overwatered until harm is done |
| **B. Water and food meters, condition in words, and when it will next need something (recommended)** | Clear for a beginner, and "will need water tomorrow afternoon" gives a reason to come back. The prediction already exists | A little less mystery |
| C. Everything, including the stress number and life average | Suits someone who likes to optimise | Turns care into watching numbers. The numbers are tuning values that will change |

With B, only the needs are predicted out loud. Stage changes and milestones stay unannounced until they happen.

## Decision 3: how an open page stays up to date

| Option | For | Against |
| --- | --- | --- |
| **A. The page asks again every minute and after each action (recommended)** | Nothing extra on the server. A plant changes slowly, so a minute is plenty | Up to a minute old |
| B. The server pushes changes as they happen (SignalR) | Immediate | A connection to keep alive for each open page, for changes that come about once an hour |

## The requests

ASP.NET Core minimal APIs, answering in JSON (confirms assumption A2).

| Request | What it does |
| --- | --- |
| `POST /api/session`, `DELETE /api/session` | Sign in and out |
| `GET /api/seeds` | The seeds on offer, by name (added while building), with a packet of how the plant will look (ADR 0024). The stored founder descriptions are not sent, because they give away hidden traits |
| `GET /api/plant` | The current plant, caught up to now, with its looks (ADR 0024). The latest plant if it has died, or none if nothing was ever planted |
| `POST /api/plant` | Plants a seed. Refused while a plant is alive |
| `POST /api/plant/care` | Water, feed, prune or touch, with a request id so that a repeated tap counts once |
| `GET /api/plants` | Past plants, newest first |
| `GET /api/plants/{id}` | One plant with its history and the gardener's notes and guesses |
| `GET /api/plants/{id}/replay` | What could be seen of it at every hour of its life (ADR 0028) |
| `PUT`, `PATCH`, `DELETE /api/plants/{id}/notes/{noteId}` | Adds, changes or deletes a note; the page makes up the id, so sending one twice keeps one (ADR 0028) |
| `GET /api/plants/{id}/guess-help`, `POST /api/plants/{id}/guesses` | What helps with a guess, and one guess for good, until the first buds form (ADR 0028) |
| `PUT /api/plants/{id}/name` | Names a plant, or takes its name away (added while building, G16) |

## Small rules

| # | Rule |
| --- | --- |
| R1 | Whether the plant is dead is checked by catching it up first, so a gardener isn't refused because of an old save |
| R2 | "One living plant" is kept by locking the gardener's row while planting, not by a database rule that Phase 3 would have to remove. No migration is needed |
| R3 | A living plant can't be thrown away to start again. Death stays final and earned (ADR 0008) |
| R4 | The server picks each plant's random seed and never sends it out |
| R5 | A sport appears in the view only once it has grown |
| R6 | At start-up the host checks that its codes match the database's lookup tables, and stops if not (ADR 0011) |
| R7 | Signing in is limited to a few tries a minute |

## One-person test

Pass with the recommended options: one process, eight kinds of request, no new library. C in Decision 1 would not pass in Phase 1.

## Consequences

- `SPEC.md` §7 gains the requests and what each view contains, and is put forward for approval. Code waits for that approval.
- The core gains the projection to the current minute (ADR 0017, 3B), and a prediction for water and food each, since the stored next event can be something the gardener isn't told about.
- While building: a plant in its last hour is shown as dying, not dead, until the hour is over, because care given before then still counts from the start of the hour and can save it. A new password signs every device out.
- Notices (ADR 0016) add `GET /api/notices`, `POST /api/notices/read` (up to the newest one seen), `DELETE /api/notices/{id}`, and `GET` and `PUT /api/notices/settings`. Web push adds `GET /api/push` (the public key and the devices), `POST /api/push/devices` and `DELETE /api/push/devices/{id}`.
