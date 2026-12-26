# 0035. Places in the garden, and the herbarium

Date: 2026-12-26 · Status: **Accepted** by Colin 2026-12-26 (1A, 2A with D kept for later, 3A, H1 to H9)

The Phase 3 spec (`docs/spec/phase-3.md`, F1 to F13) says what the garden does. This records how it is built and the small rules the spec left open. It adds migration `0017_garden.sql`, applied to the real database 2026-12-26. It replaces the settled rule "one living plant at a time" (ADR 0023), as ADR 0034 decided.

## Decision 1. Where a plant's place is kept

| Option | For | Against |
| --- | --- | --- |
| **A. On the plant: `place_code`, one of twelve rows in the lookup `garden_place` (recommended)** | The database itself makes sure that a place holds one plant. The history of spots, which a replay reads, stays as it is | Two plants that change places need three small steps, because a place can't hold both for a moment |
| B. A number in the history of spots (`plant_spot`) | One table for everything about where a plant is | Every move inside one spot would be in the history that replays read, though it changes nothing for the plant. The database can't easily keep two plants from one place |
| C. No fixed places, only an order on the page | No migration | F6 (choose a place, change places) isn't possible |

## Decision 2. How the herbarium knows what to show

| Option | For | Against |
| --- | --- | --- |
| **A. Worked out from the plants' replays when it is opened (recommended)** | Counts from the very first plant (F12) without a table to fill. A finished plant is worked out once and then remembered while the API runs | Takes longer with many plants: 0.15 seconds for 12 plants, and the first opening after a restart is the slowest |
| B. A table with a row for each find | Always fast | A second record of what the lives already say, which must be filled for old plants and can disagree with them |
| D. The catch-up records each find as it happens, and replays fill in the past (Colin's idea, 2026-12-26) | Always fast, and a find could send a notice such as "First yellow flower in your herbarium" | Another table, and a refill whenever the rules for finds change. The pictures still come from replays, because a plant's finest day is only known later |

**Colin chose A for now and keeps D as an option for later.** A's results can fill D's table, so nothing is lost by waiting. Reasons to change: the herbarium feels slow, or notices about finds are wanted.

## Decision 3. How the same news of several plants becomes one message

| Option | For | Against |
| --- | --- | --- |
| **A. The sender waits 5 seconds and joins what is waiting for the same device with the same news (recommended)** | Almost immediate. Notices and their settings stay one for each plant | News of different hours stays separate, such as one plant thirsty at 9 and another at 11 |
| B. One message an hour | Fewer messages | A frost warning or a first flower can be an hour late |
| C. One message a day | Fewest | Too late for water and frost |

## Small rules

- **H1.** Planting without naming a place takes the first free one in the chosen spot. The first plant gets place 1 of the spot it is in. Older plants, all dead by then, are cleared at the time the next one was planted.
- **H2.** "Move into the greenhouse" and "Move outdoors" take the first free place there. If there is none, the page says so, and "Choose its place" lets two plants change places.
- **H3.** A dead plant can't be moved or change places. It has to be cleared first.
- **H4.** Clearing a dead plant doesn't ask. Taking out a living one asks, and "Keep it" is the button in focus. The same goes for cutting a branch and deleting a note.
- **H5.** A plant taken out alive didn't die. It is kept as it last was, has no cause of death, and its replay ends there. Messages about it that weren't sent yet are dropped.
- **H6.** "Water all" and "Feed all" save each plant by itself. If something fails halfway, trying again doesn't water any plant twice.
- **H7.** A plant without a name goes by its kind everywhere, such as "Tall amber", in place of "Your plant". Messages name up to three plants and then say "and 2 more".
- **H8.** The specimen is the first plant that showed something, drawn on its finest day. A flower counts once it has opened. What grew on a mutated branch counts too.
- **H9.** The page is dark while it is night for the outdoor plants, or for the greenhouse if nothing grows outdoors. Each picture keeps its own time of day.

## What changes in the API

`/api/plant` and what was under it are gone. The page is the only one that used them.

| Address | What it does |
| --- | --- |
| `GET /api/garden` | Every plant in a place, caught up to now |
| `POST /api/garden` | Plants a seed, in a place if one is named |
| `POST /api/garden/care` | Water all or feed all, with a request id |
| `GET /api/garden/{id}`, `POST /api/garden/{id}/care` | One plant, and care for it |
| `POST /api/garden/{id}/place` | Moves it, or changes places |
| `DELETE /api/garden/{id}` | Clears a dead plant or takes out a living one |
| `GET /api/herbarium` | The specimens. A hidden trait is there only once it has shown |

## Tried

- **C1:** a plant 20 days old in a database at migration 0016, then updated: its replay is the same to the last byte. On two copies of the real database, the old and the new version gave the first plant the same replay, byte for byte (2026-12-26).
- **C2:** twelve plants of the seven kinds in the greenhouse: at most 4 visits a week, and none was ever stressed.
- **C3:** a test with several plants thirsty at once: one message.
- **C4:** twelve plants open in about half a second in a browser slowed to a sixth of its speed. Colin's phone is still to be tried.
- **C11:** by keyboard and at phone size, with no accessibility problems found by an automatic check. Not tried with a real screen reader.
