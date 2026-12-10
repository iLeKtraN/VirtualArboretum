# 0001. How a plant ages while the gardener is away

Date: 2026-12-09 · Status: **Accepted** 2026-12-09 (Colin)

Answers `SPEC.md` §2.2 and `KNOWN-GAPS.md` G2 once accepted.

## Context

A plant keeps living when nobody is looking. Something has to move its biological clock, health and life stage forward between visits. There are two basic ways: work it out from timestamps when the plant is next read (lazy catch-up), or advance every plant on a schedule (background tick). The choice decides what the database stores and whether the host needs an always-on scheduler, so it must be settled before the persistence layer is designed.

Constraints that apply to every option:

- **Settled:** the world clock gates the biological clock (`ARCHITECTURE.md`). Growth is only permitted at some world times (day/night now, seasons from Phase 2), so ageing over a gap cannot be one multiplication. It has to walk through the gap and ask the environment port what was permitted.
- **Settled:** a visit to another arboretum is a read-only query.
- **Spec §9:** two plants with the same genome, seed and care history live identical lives.
- **One-person test** (`AGENTS.md`).

## Options

| Option | How it works | For | Against |
| --- | --- | --- | --- |
| **A. Lazy catch-up, checkpointed** | Plant row stores its state *as of* a world time. On any read or care action, a pure function `Advance(state, from, to, careEvents, environment)` steps from the checkpoint to now on a fixed step grid (e.g. one world hour), then the new state is saved. | No scheduler, nothing runs while nobody visits. Cost scales with visits, not with plant count. Pure function, so it is trivially testable and deterministic with an injected clock. A read-only visit can run the same function without saving, which fits the settled visiting rule. Works under any host, including IIS with idle shutdown. | Long absences mean many steps per read (one real year at hourly steps is ~8,800 steps: cheap, but must be bounded). Must be **path independent**: visiting more often must not change the outcome (see rule below). Later phases where plants affect each other (pollination, Phase 3+) need neighbours caught up to the same instant before they interact. No push events (e.g. "your plant is wilting") without something that runs on its own. |
| **A2. Lazy, full replay from birth** | Store only genome, seed, planted time and care events. Recompute the whole life on every read. No state columns. | Simplest schema. No checkpoint drift. Every bug fix and rule change applies to every plant. | Cost grows with plant age. A balance tweak can retroactively change a living plant's past, including killing it. Stage history shown to the gardener can change under them. |
| **B. Background tick** | A scheduled job advances every living plant every N minutes and saves the new state. Reads just load the row. | Reads are trivial. State is always current, so notifications, leaderboards and cross-plant interactions see one consistent "now". Familiar model. | Needs an always-on process. In-process `BackgroundService` is easy in .NET, but stops when IIS recycles or idles the app pool (ties into `KNOWN-GAPS.md` A8). Cost scales with plant count times ticks, whether anyone visits or not. Missed ticks (downtime, deploys) still need catch-up logic, so option A's code is needed anyway. Determinism depends on tick timing unless ticks are also on a fixed grid. Multi-instance hosting would need a lease so two hosts don't tick the same plant. |
| **C. Hybrid: A as source of truth, optional sweep** | Option A, plus a later, optional in-process job that calls the same `Advance` function (e.g. nightly) for features that need it: notifications, or catching up a whole garden before pollination. | Keeps A's simplicity for Phase 1. The sweep is an add-on, not a dependency: if it stops, nothing breaks, plants still catch up on visit. Gives a path for Phase 3+ cross-plant work without a redesign. | Two callers of one function to keep in mind. Not needed in Phase 1, so it is a future decision, not a present one. |

### Rule that any lazy option must follow: path independence

`Advance(Advance(s, t0, t1), t1, t2)` must equal `Advance(s, t0, t2)`. Visiting a plant must never change its life; only care must. In practice:

- Steps sit on a fixed grid anchored to absolute world time, not to the visit time.
- Checkpoints are saved only on grid boundaries (or the partial step is not saved).
- Care events are applied at their recorded world time, in order, inside the step walk.
- Randomness is drawn from a source seeded by plant seed + step index, never by call order.

This also gives Spec §9's determinism criterion a concrete test: same plant, visited hourly vs once, ends in the same state.

## Notifications and shared arboretums

Raised by Colin 2026-12-09: how does each option support notices about a plant's status, and notices involving visitors or other cultivators sharing the arboretum?

- **Lazy catch-up alone cannot push.** Nothing runs between visits, so nothing can notice that a plant started wilting at 3 a.m.
- **Predicted next event (recommended with C).** Every time a plant is advanced, the core also works out the next notable moment if nothing changes: "wilts at T unless watered", "flowers at T". The plant row stores `next_event_at` and `next_event_kind`. A small in-process job runs every few minutes, finds plants whose `next_event_at` has passed (one indexed query), advances only those, and writes a notice. A care action recomputes the prediction, so a watered plant's wilt notice simply moves or disappears. Cost scales with events, not with plant count, and if the job stops, plant state is still correct; only notices are late.
- **Visitors and other cultivators (Phase 4).** Reading another gardener's plant runs `Advance` without saving, so a visitor always sees the current state and the visit stays read-only. Notices to others ("a plant near you has flowered", "a visitor admired your oak") come from the same event mechanism: when an event fires, the notice is fanned out to whoever follows that plant or region. A visit itself can write a notice for the owner, since a notice is not a change to the visited plant.
- **Background tick (B)** also supports notices, by checking every plant on every tick, but pays for every plant whether or not anything is happening.

Effect on the recommendation: notices move option C from "later, maybe" to "planned". Phase 1 still needs no job, but the `next_event_at` columns are cheap and could be in the first migration so notices need no schema change later. A `notice` (outbox) table can wait until notices are specified.

## One-person test

| Option | Result |
| --- | --- |
| A | Pass. Nothing to run or monitor. |
| A2 | Pass, until plant lifetimes get long. |
| B | Borderline. No external infrastructure, but needs an always-on host and handling for missed ticks. |
| C | Pass. The sweep is optional and in-process. |

## Data and schema consequences

Indicative only. No schema is designed until this ADR is decided.

| Option | Plant | Other tables | Not needed |
| --- | --- | --- | --- |
| A | Genome, seed, planted at, current stage, biological age, health/vigour values, `state_as_of` (world time, on the step grid), row version for concurrent reads/writes | `care_event` (plant, action, occurred at), append-only, the input to catch-up. `stage_transition` log written during catch-up, for the gardener's short history (Spec §7) | Scheduler, job or lease tables |
| A2 | Genome, seed, planted at only | `care_event` | Any state columns |
| B | Same as A plus `last_ticked_at` | `care_event`; optionally a growth history written each tick (grows with plants × ticks); a lease/lock table if more than one host | |
| C | Same as A, plus `next_event_at`, `next_event_kind` | Same as A, plus a `notice` outbox table when notices are specified | |

A note on A: keeping `care_event` append-only and never deleting it means a full replay (A2) stays possible for tests and debugging, without making it the production path.

## Decision

**Accepted by Colin, 2026-12-09:** **A (lazy catch-up, checkpointed)** for Phase 1, with the path-independence rule written into the spec, and C (predicted next event plus a small in-process job) planned for notices and Phase 3+ cross-plant work. Reason: it passes the one-person test outright, makes determinism testable, matches the read-only visiting rule, and the tick option would need the same catch-up code anyway for missed ticks.

## Consequences

- `SPEC.md` §2.2 answered; §3.1 gains `state_as_of`; §8 Persistence describes checkpoint + care events; §9 gains a path-independence acceptance test.
- `ARCHITECTURE.md`: no scheduler component; the step size becomes a core constant to set in the spec.
- `KNOWN-GAPS.md` G2 closed. A new Phase 3 gap: how neighbouring plants are caught up to the same instant before they interact.
