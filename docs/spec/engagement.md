# Features that keep gardeners engaged

Version 0.1 · Status: **Draft.** The list and its principles were agreed by Colin on 2026-12-25. The details of each feature are not approved, and no code is written for one until they are.

## Principles

1. A feature belongs here if it makes the gardener look at the plant more closely. If it only makes them open the page more often, it is left out.
2. Being away is never punished, except by what neglect does to the plant (SPEC §4).
3. Hidden traits stay a surprise. No feature hints at what a plant carries (ADR 0009).

**Left out on purpose:** daily streaks and login rewards, anything that speeds up growth, and leaderboards.

## Where each one belongs

| # | Feature | Phase |
| --- | --- | --- |
| E1 | Growth replay | 1b |
| E2 | Field journal | 1b |
| E3 | Predict, then see | 1b |
| E4 | Herbarium | 3 |
| E5 | Family tree | 3 |
| E6 | Naming a new variety | 3 |
| E7 | Giving seeds | 4 |
| E8 | Seasonal sightings | 4 |

**Phase 1b** follows Phase 1 and needs only one plant, no location and no other gardeners. It is kept apart so that Phase 1 can be finished as specified.

## Phase 1b: looking back

The open points below are settled in ADR 0028, and the approved details are in `phase-1b.md`.

### E1 Growth replay

- When the gardener returns, the page can play what changed since their last visit.
- A plant's whole life, living or dead, can be played in about half a minute.
- It shows only what could be seen at the time. With reduced motion, it steps through still pictures.
- **To settle:** the pictures can be worked out again from the plant's seed and its care log, or kept as the plant grows. Working them out stores nothing, but later rules (ADR 0017) could change an old plant's story. Also: does the replay start by itself or on a tap?

### E2 Field journal

- Each plant has a journal with a pressed drawing from each stage it reached, the gardener's own notes with dates, and its final height and age.
- It stays readable after the plant dies, beside its history (SPEC §7.5).
- It covers plants from before the feature existed, as far as their history allows.
- **To settle:** note length, whether notes can be edited or deleted, and the migration that stores them.

### E3 Predict, then see

- The gardener can guess something that will show later, such as the day of the first flower. The page keeps the guess and shows it beside what happened.
- It is optional and private. There is no score beyond how close it was.
- **To settle:** what can be guessed, and whether the page may help with an average. In Phase 3 guesses can cover a seedling's colour and form.

## Phase 3: a garden

### E4 Herbarium

- A collection of the flower colours, leaf forms and hidden traits the gardener has grown, each with a pressed specimen and the plant it came from.
- What hasn't been found yet is a blank mount without a name or hint. Plants grown before Phase 3 count.
- **To settle:** whether showing the number of blank mounts already gives too much away.

### E5 Family tree

- Shows a plant's parents and offspring, and in which of them a visible trait appeared.
- **To settle:** it must not reveal genes a plant carries but doesn't show, beyond what the family itself makes plain.

### E6 Naming a new variety

- A gardener who breeds a line that comes true from seed can name it, and the name goes with its seeds.
- **Settled for Phase 3** in `phase-3.md` (F26) and ADR 0036, Decision 6. **To settle for Phase 4:** unique and acceptable names.

## Phase 4: a regional arboretum

Judged again against the one-person constraint when the phase is re-scoped, like everything in it. ADR 0045 (proposed) does that and answers most of the open points below.

### E7 Giving seeds

- A gardener can give seed they hold to another gardener. There is no trading, price or request.
- **To settle:** whether gifts must stay in one region (ADR 0018) and how they count against the collecting allowance.

### E8 Seasonal sightings

- Now and then something rare can be seen in a region for a while, such as an unusual bloom, by everyone there. It always returns, as seed seasons do (ADR 0018).
- It never changes mutation rates.
- **To settle:** what appears, how often, and whether anything can be collected from it.
