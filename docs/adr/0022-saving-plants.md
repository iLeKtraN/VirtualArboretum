# 0022. Saving plants in SQL Server

Date: 2026-12-24 · Status: **Accepted** 2026-12-24 (Colin, by merging PR 13): 1A, P1 to P7

How the host saves, cares for and catches up a plant (ADR 0017 build order, step 7). Most of it was settled already: the tables (ADR 0005), the state document (ADR 0015), and one transaction per write under a lock on the plant's row (ADR 0017, Decision 7). This record covers what was left: how the code talks to the database, and the details in `KNOWN-GAPS.md` G13.

## Decision 1: how the code talks to the database

| Option | For | Against |
| --- | --- | --- |
| **A. Plain SQL through `Microsoft.Data.SqlClient` (recommended)** | Already in the project through the migration runner, so nothing new to keep up to date. The row lock, the order of statements and the `json` columns are written out where they can be checked | More lines for each query. There are about ten |
| B. Dapper | Shorter reading and writing code | A new dependency to save perhaps 60 lines. The lock and the transaction still have to be written by hand |
| C. Entity Framework Core | Tracks changes and writes the SQL | The largest dependency of the three. It has no row-lock hint, so the most important query would be raw SQL anyway, and it would want to own a schema that migrations already own |

## Decision 2: details of a catch-up (G13)

| # | Rule | Why |
| --- | --- | --- |
| P1 | Care given in the hour before a new plant's life starts counts in its first step | Watering a seed straight after planting it should do something |
| P2 | A catch-up reads care **at or after** the checkpoint, and all care for a plant still at its start | A checkpoint at 15:00 has not lived the step that starts at 15:00. `SPEC.md` §8 said "after", which would lose care given exactly on the hour |
| P3 | `next_event_at` holds the moment a catch-up can first produce the event, the end of its step. The event itself is dated at the start of the step | Otherwise the notice job finds the plant due an hour early and does its work for nothing |
| P4 | Care is never dated earlier than what is already saved for the plant, even if the server's clock is set back | It would land behind the checkpoint, where nothing reads it |
| P5 | Times are cut to the millisecond, never rounded | Rounding could move 14:59:59.9996 into the next step |
| P6 | Recording care also works out `next_event_at` again | Watering a plant changes when it will next be thirsty |
| P7 | `rules_version` reads `R1 C1`: rules file version, then the genome's catalogue version | Short, and in the style of the genome header |

What a care request can answer: `Recorded`; `AlreadyRecorded`, when the same `client_request_id` came before; `PlantIsDead` (ADR 0017, S4); or `TouchNotRecorded`, when a touch closes no leaves for the first time (ADR 0021, 2B). The core answers that last question by living the next hour with and without the touch, so it can't disagree with what the catch-up later finds.

## How it is tested

The tests run against a real SQL Server 2025. They create a new database with the migration runner and drop it at the end, so they also check every migration. The server comes from the environment variable `VIRTUALARBORETUM_TEST_SERVER`; without it these tests are skipped and say so.

- Eight plants live 35 days of random visits and care through the database. Living the stored care log again in one go must give the same plant, the same history and the same prediction.
- Eight workers care for and catch up one plant at the same time while hours pass. No care may be lost.

Breaking the row lock, P2, P3 or P4 on purpose made these tests fail, as it should.

## One-person test

Pass. One class, `PlantStore`, holds every query. No new service and no new library.

## Consequences

- New project `VirtualArboretum.Persistence.SqlServer`. `ARCHITECTURE.md` lists the direct reference to `Microsoft.Data.SqlClient` 6.1.4, the version the runner already uses, with the same security pin.
- `SPEC.md` §8 changes "after `state_as_of`" to "at or after", and gains P3 and P4.
- `KNOWN-GAPS.md`: G13 closes. G15 opens: how many plants a Phase 1 gardener may have.
- The host still has to write notices inside this transaction (ADR 0016) and work out the part of an hour up to now for display (ADR 0017, 3B).
