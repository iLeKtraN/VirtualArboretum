# Virtual Arboretum — Project Handoff

Nov 25, 2026 · @Colin OKeefe

## Purpose

This document restarts the virtual arboretum concept as a formal project, carrying forward every decision made in the exploratory conversation of November 2026. Upload it to a dedicated Claude project as the first piece of knowledge, so the arboretum's context never competes with DaviForm or the framework.

The first deliverable is a specification, not code. It should cover a single plant living a full life cycle, with the environment behind a port so that the shared world can grow around the plant later without changing it.

## Origin and vision

The concept dates from about 2000: an online forest that grows both procedurally and through people's care. Gardeners log in, plant foliage and come back regularly to tend it, much like a virtual pet. A plant grows and flowers, or wilts and dies, depending on how it is looked after.

- **Shared arboretum:** gardeners can see each other's plants in a common space.
- **Life cycles:** each plant passes through growth stages, flowering and seeding.
- **Pollinators:** animated bees and birds carry pollen, seeding new plants and producing cross-pollinated hybrids.

It is an entertainment project. Its appeal is delight and the patience of slow growth, not utility.

## Why it was shelved, and the governing constraint

It was shelved because a persistent, always-on, many-user simulation was too complex to build and run alone, and other obligations left no time for it. That was a sound judgment about operating cost, not doubt about the idea.

The constraint that follows governs every design decision: **one person must be able to build, run and maintain it.** Each feature should be tested against that limit before it enters the spec. What has changed since 2000 is a self-hosted .NET stack you already know, agent-assisted implementation, and much cheaper persistent hosting.

## Settled decisions

These came out of the November 2026 conversation and should not be reopened without a reason.

| Area | Decision |
| --- | --- |
| Starting slice | A single plant through a full life cycle, outside any shared environment, with gardener interaction |
| Time | Plant life cycle compressed by a factor still to be set; real-world seasons and day/night follow the gardener's approximate location |
| Clock model | Two clocks: a real-time world clock (seasons, day/night) gates a compressed biological clock (rate of maturation) |
| Genome | Present from the first plant; genetic principles applied loosely, with room for fantasy traits |
| Genetics shape | Simple dominant/recessive traits for discrete features, blended traits for continuous ones, a small mutation rate, fantasy traits inherited by the same rules |
| World grid | Hexagonal overlay of the Earth defining large regions with local variance (H3 is the candidate library) |
| Sharding | One arboretum per region; others may visit through a portal but take part only in their own geocentric arboretum |
| Visiting | A visit is read-only: a query against another shard, never a command |
| Weather | Virtual weather, water cycle and global air currents as structured chaos |
| Cross-region spread | Pollen can cross hex borders, by wind direction and distance |
| Travellers | Participation follows the gardener's actual location; travellers can bring seed in or carry seed home, acting as pollinators |

## Architecture direction

The plant core depends on a single environment port, so the same plant runs unchanged in a test fixture or the full world. This is the ports-and-adapters pattern you already use on DaviForm, applied to a living thing.

&#91;embedded content: plant core, environment port and adapters by phase\]

Phase 1 builds the core and a fixed test environment. The world layer is a later adapter on the same port. The world clock gates the plant's compressed biological clock but never sets its rate directly.

## Open questions

The first two shape the plant core and should be answered in the spec's opening pages. The rest can wait for their phase.

**For the single-plant spec**

- [ ] What is the compression factor, and is it one value or set per species or life stage?
- [ ] How does a plant age while the gardener is away: worked out from timestamps on each visit, or advanced by a background tick?
- [ ] Which genes does the first genome carry, and which are fantasy traits?
- [ ] What care can a gardener give (water, feed, prune, shelter), and how does neglect lead to wilting and death?
- [ ] How is a plant drawn: procedurally from its genome and stage, or from assets chosen by them?

**For the world layer**

- [ ] Which H3 resolution makes a region, and should sparse regions merge into their parent cell until enough gardeners join?
- [ ] How do a home garden and a gardener's current location relate when they travel?
- [ ] How strict should location verification be, given that GPS spoofing is the main way to cheat?
- [ ] Does carried seed need to suit the destination's climate, so that some introductions fail?
- [ ] Does the weather model run on coarse hexes at a fixed tick, and from a fixed seed so seasons can be replayed?

## Proposed phasing

Each phase should be finished and usable on its own before the next begins. Phase 1 is the whole of the first specification.

1. **One plant.** A full life cycle driven by a genome, gardener care and a fixed test environment behind the environment port.
2. **Real time and place.** The world clock arrives: seasons and day/night from the gardener's location, gating the compressed biological clock.
3. **A garden.** Several plants per gardener, with pollination and hybrids inside one garden.
4. **A regional arboretum.** One H3 region as a shard, gardeners seeing each other's plants, and in-region pollinators.
5. **The connected world.** Portals for read-only visits, weather and wind carrying pollen across regions, and travellers carrying seed.

Phases 4 and 5 are where the one-person constraint bites hardest. They should be re-scoped against it when you reach them, not now.

## Working conventions

These mirror how you already run DaviForm and the framework, so the project starts with the same discipline.

- **Design before implementation.** The spec is approved before any code, and scope questions raised mid-task are surfaced, not settled quietly.
- **Settled decisions stay settled.** The table above is the project's do-not-relitigate list, and a change to it is recorded with its reason.
- **Options before recommendations.** Contested choices get a for/against table before a decision.
- **A status file as ground truth.** A PROJECT-STATUS.md, uploaded periodically, outranks anything a chat assumes.
- **Versioned documents.** The spec carries a version number and a changelog from v0.1.
- **Proposed stack, to confirm:** self-hosted .NET 10 and SQL Server, with no cloud-only dependencies, which is consistent with your other work.
