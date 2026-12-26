# 0033. The seed shelf and the drawer

Date: 2026-12-25 · Status: **Proposed**, for Colin to accept with the pull request

The Phase 2 spec (`docs/spec/phase-2.md`, R25 to R30) says what the seed shelf does, and ADR 0032 which seeds are on it. This records how it is built and the small rules the spec left open. It adds migration `0016_seed_drawer.sql`, which waits for Colin's go-ahead.

## Decision 1. Where the shelf is written down

| Option | For | Against |
| --- | --- | --- |
| **A. A reviewed file, `shelf/seed-shelf.json` (recommended)** | Order, seasons and Latin names can be corrected without touching the database; founders stay as they are | The program must check that the file and the database agree |
| B. A lookup table | The database checks it | A migration for every spelling mistake, though only the program reads it |
| C. In the founder files | One file for each plant | A loaded founder can never change (ADR 0014), and `annual-01` is loaded |

The API doesn't start if a seed on the shelf isn't in the database, or if the drawer's table is missing.

## Decision 2. How a seasonal seed is planted

| Option | For | Against |
| --- | --- | --- |
| **A. Taken first, then planted from the drawer (recommended)** | One rule: one seed a season (R28), whether it is planted now or next year | One more tap for someone who wants to plant it at once |
| B. Also straight from the shelf | One tap less | Two ways to use up the same seed, which has to be explained |

## Small rules

- **K1.** A season lasts until the next one begins: three whole months, about 13 weeks. So one seasonal seed is always there, and each comes back on the same day every year.
- **K2.** Dates go by the gardener's time zone (`Plants:TimeZone`).
- **K3.** Without a place, the seasons north of the equator count, and the shelf says so with a link to set a place.
- **K4.** In the tropics (R27) a month is wet when it has more rain than the average month. The spring seed comes with the first wet month. Where the year has two rainy seasons, the one with more rain counts. Where it rains the same all year, the half of the globe decides.
- **K5.** A gardener can take one seed of each kind each time its season begins. Taking it twice changes nothing. After moving to a place with other seasons, a kind can be there again sooner; nothing is gained by it with one living plant at a time, so it isn't prevented.
- **K6.** The oldest seed in the drawer is planted first. Planting takes it out in the same transaction, so it can't be lost or planted twice.
- **K7.** The notice of new seed comes once a season, in the list only, unless the seed has been taken already. It never goes to a device, and the choices for devices don't offer it.
- **K8.** The page says "This season" and "Next is ..." and doesn't name the season, because a tropical year has no spring.
- **K9.** The common name and the Latin name are also shown on the plant's page, in its journal and with past plants. A plant whose founder isn't on the shelf shows no Latin name.

## One-person test

Pass. One table, one short file and one hourly job in the program that runs already. No new service or dependency.

## Recommendation

**1A, 2A, and K1 to K9.**

## Consequences

- The API needs migration 0016 and the six new founders before it starts. The runner loads both in one run.
- The founders can't be taken out again once they are loaded.
- Adding a plant later means a founder file, a line in the shelf file and, if it is seasonal, nothing more.
