# Virtual Arboretum

An online forest that grows both procedurally and through people's care. Gardeners plant foliage and come back to tend it, much like a virtual pet. A plant grows, flowers and seeds, or wilts and dies, depending on how it is looked after. In later phases gardeners share a regional arboretum, and pollinators carry pollen between plants to produce hybrids.

It is an entertainment project. Its appeal is delight and the patience of slow growth, not utility.

## Vision

- **Shared arboretum:** gardeners can see each other's plants in a common space.
- **Life cycles:** each plant passes through growth stages, flowering and seeding.
- **Pollinators:** animated bees and birds carry pollen, seeding new plants and producing cross-pollinated hybrids.

## Background

The concept dates from about 2000. It was shelved because a persistent, always-on, many-user simulation was too complex to build and run alone, and other obligations left no time for it. That was a sound judgment about operating cost, not doubt about the idea.

What has changed since then: a self-hosted .NET stack Colin already knows, agent-assisted implementation, and much cheaper persistent hosting. The project was restarted formally in November 2026 and is kept separate from DaviForm and the framework, so its context never competes with theirs.

> **Status:** Phase 1 (One plant), early build. The first real plant is alive and tended on a page in the browser. Phase 2 (seasons, weather and place) is built, and so are the first three of four parts of Phase 3 (a garden with several plants, pollen and seeds, and a first shrub). Each part of the specification is approved before it is built.

## The governing constraint

**One person must be able to build, run and maintain it.** Every feature is tested against that limit before it enters the spec. This constraint follows directly from why the project was shelved in the first place.

## Repository layout

| Path | Contents |
| --- | --- |
| `README.md` | This file |
| `AGENTS.md` | Rules for AI coding agents and contributors working in this repository |
| `CLAUDE.md` | Imports `AGENTS.md` for Claude Code |
| `CHANGELOG.md` | Versioned record of changes to code and documents |
| `docs/SPEC.md` | The Phase 1 specification (versioned, starts at v0.1) |
| `docs/ARCHITECTURE.md` | System shape: plant core, environment port, adapters, stack |
| `docs/PLAN.md` | Phasing and the current work plan |
| `docs/HANDOFF.md` | Living status file: where things stand and what is next |
| `docs/KNOWN-GAPS.md` | Open questions, unknowns and deliberate omissions |
| `docs/DEPLOYMENT.md` | How to build, host and run it on self-hosted infrastructure |
| `docs/adr/` | Architecture decision records (options before recommendations) |
| `docs/spec/` | Annexes to the spec, as it grows (genome tables, care rules, etc.) |
| `src/` | .NET source; the solution is `VirtualArboretum.slnx` at the root |
| `wild/` | What grows wild: each kind's seasons, and which genes occur how often, and the four sightings of the year (ADR 0046) |
| `regions/` | The open regions of the world with their names and parks, one file each (ADR 0046) |
| `rules/` | Versioned care, stress and life cycle numbers, and those for insects |
| `catalogue/`, `founders/` | The gene catalogue and the founder plants, loaded into the database by the runner |
| `shelf/` | Which founder is on the seed shelf when, and the Latin names |
| `tests/` | Automated tests |
| `db/migrations/` | SQL Server schema migrations |
| `contract/` | What the front-end and back-end teams promise each other, with sample answers |
| `web/` | TypeScript/CSS front end |
| `docs/archive/` | The original November 2026 handoff (`.md` and `.pdf`), archived after its content was migrated |

## Proposed stack (to confirm)

Self-hosted .NET 10 and SQL Server, a TypeScript and CSS front end, and no cloud-only dependencies. See `docs/ARCHITECTURE.md`.

## Getting started

With the .NET SDK (10 or later) installed, `dotnet test` from the repository root builds everything and runs the tests. There is nothing to play with yet. To understand the project, read in order:

1. `docs/HANDOFF.md` (current state)
2. `docs/ARCHITECTURE.md` (settled decisions and system shape)
3. `docs/SPEC.md` (what Phase 1 must do)
4. `AGENTS.md` (how to work here)
