# Plan

Each phase is finished and usable on its own before the next begins. Phase 1 is the whole of the first specification. Phases 4 and 5 are re-scoped against the one-person constraint when reached, not now.

## Phases

| # | Phase | Outcome | Status |
| --- | --- | --- | --- |
| 1 | One plant | Full life cycle from a genome, gardener care, fixed test environment behind the port | **In build** (spec approved) |
| 1b | Looking back | Growth replay, field journal and guesses for one plant (`spec/engagement.md`) | **Built** (`spec/phase-1b.md`); B4 to B6 wait for the first real plant, a restore and a phone |
| 2 | Real time and place | World clock: seasons and day/night from location, gating the biological clock | **Built** (`spec/phase-2.md`); D4, D6 and D7 wait for the containers, a week of rain and a phone |
| 3 | A garden | Several plants per gardener, pollination and hybrids in one garden | `spec/phase-3.md` approved; parts 1 to 3 of 4 built: the garden (ADR 0035), pollen, seeds and families (ADR 0036), a shrub (ADR 0037). Part 4 (soil, shade, self-sown seedlings): designed (ADR 0044); all 3 steps built: soil, shade and shared water (migration 0026), seeds on the ground and seedlings (0027), notices and the trait that warns neighbours (0028) |
| 4 | A regional arboretum | One H3 region as a shard, shared viewing, in-region pollinators | Re-scoped in ADR 0045 (accepted), with five parts. `spec/phase-4.md` approved. Part 1, the wild: designed (ADR 0046, accepted), steps 1 (regions and parks), 2 (wild plants and finds) and 3 (sightings) built, step 4, the mark for being there, waits. Part 2, gardeners and visits: ADR 0047, accepted; all three steps (gardeners, visits, leaving) built. Part 3, giving seeds: ADR 0048, accepted; both steps (giving, following) built. Part 4, pollen from outside: ADR 0049, accepted; step 1, wild pollen, built; step 2, pollen between gardens, waits until two gardeners share a region or for the living park. Part 5, the living park: ADR 0050, accepted; step 1, the park, built; step 2, what it gives back (ADR 0051), built; birds between zones (ADR 0052), built; names for its crosses (ADR 0053), built; polls wait for a second gardener in a zone |
| 5 | The connected world | Portals, weather and wind carrying pollen, travellers carrying seed | Not started, re-scope first |

## Phase 1 milestones

| # | Milestone | Done when | Status |
| --- | --- | --- | --- |
| 1.0 | Guidance documents and structure | This set of docs exists | Done |
| 1.1 | Opening questions answered | SPEC §2 answered, ADRs written for compression and ageing model | Done |
| 1.2 | Genome and life cycle specified | SPEC §3 approved | Done |
| 1.3 | Care and neglect specified | SPEC §4 approved | Done |
| 1.4 | Port, rendering, UI, persistence specified | SPEC §5–8 approved | Done |
| 1.5 | Spec v1.0 approved | All sections approved, acceptance criteria final | Done |
| 1.6 | Solution scaffold | .NET solution, test projects, CI-free local build (`dotnet test`) | Done |
| 1.7 | Plant core | Genome, life cycle, clocks, care, with deterministic tests | Done |
| 1.8 | Fixed environment adapter | Scripted environments for tests and demo | Fixed environment done; conditions that change over time when a test needs them |
| 1.9 | Persistence and API | Plant saved, restored and caught up; care commands | Done: `PlantStore`, `GardenStore`, the API, in-app notices and web push |
| 1.10 | Front end | Gardener can view and tend the plant | Done; to be tried on a real phone |
| 1.11 | Self-hosted deployment | Runs on Colin's own host per `DEPLOYMENT.md` | In progress (ADR 0026) |

## Phase notes

- **Phase 1** is the whole of the first specification: a full life cycle driven by a genome, gardener care and a fixed test environment behind the environment port.
- **Phase 1b** adds ways to look back on a plant's life. It follows Phase 1 so that Phase 1 can finish as specified.
- **Phase 2** brings the world clock: seasons and day/night from the gardener's location, gating the compressed biological clock. Includes local weather, a greenhouse beside the outdoors (ADR 0029) and a seasonal seed shelf (ADR 0018).
- **Phase 3** adds several plants per gardener, with pollination and hybrids inside one garden. Also the herbarium, family tree and named varieties (`spec/engagement.md`), and the start of the self-sustaining garden (KNOWN-GAPS W12).
- **Phase 4** makes one H3 region a shard: gardeners see each other's plants, with in-region pollinators. Includes wild flora and hotspots (ADR 0018), judged again when the phase is re-scoped. Also giving seeds and seasonal sightings (`spec/engagement.md`).
- **Phase 5** adds portals for read-only visits, weather systems and wind carrying pollen across regions, and travellers carrying seed.
- Phases 4 and 5 are where the one-person constraint bites hardest.

## Next actions

1. Try a real phone through Tailscale, then set up the separate PC (ADR 0026) and test a restore: the open acceptance criteria (SPEC §9).
2. Confirm the remaining assumptions in `KNOWN-GAPS.md` (stack, hosting).
