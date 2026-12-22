# 0018. Seed seasons and wild hotspots

Date: 2026-12-22 · Status: **Accepted** 2026-12-22 (Colin), for Phases 2 and 4; nothing here changes Phase 1

Answers Colin's questions of 2026-12-22: should seeds and saplings be available only at certain times, and should geographic zones have hotspots with denser natural flora? Colin agreed to the direction, then accepted this ADR, the same day. Raises `KNOWN-GAPS.md` W7 to W9.

## Context

### Agreed by Colin, 2026-12-22

- Availability follows the seasons, and every window comes back.
- Gardeners keep what they collect and plant it whenever they like.
- A few common annuals are always available.
- Saplings get shorter, rarer windows.
- Hotspots come from parks, gardens, reserves and resorts. **Population never raises wild density.**
- Every zone has a decent minimum density. Hotspots add variety and slightly better odds of a rare find, never exclusive access.

### Assumptions in the draft, accepted with it

- **Assumption 1:** hotspots are visited on a virtual map, not in person (Decision 6).
- **Assumption 2:** being there in person may earn a small bonus (Decision 7).
- **Assumption 3:** precise locations are never stored (Decision 7).

### Already settled, and what it means here

| Settled | Effect on this proposal |
| --- | --- |
| The world is a hexagonal grid of large regions, one arboretum each (H3 is the candidate; W1 leaves the size open) | A "zone" is a **region**. No second geography is needed |
| A visit to another arboretum is read-only; gardeners take part only in their own | Collecting changes data, so a virtual visit can collect only in the gardener's **current region**. Hotspots elsewhere can be viewed |
| Participation follows actual location; travellers carry seed (Phase 5) | Collecting far away means travelling there |
| Care and conditions never change how often hidden traits arise (ADRs 0008, 0009) | "Better odds" cannot mean more mutations (Decision 8) |
| The core knows only the environment port | Seed windows live in the host. The port's planned "in season" value says whether a plant may flower, not what is on the shelf. Both should read one season calendar |

## Decision 1: what sets a window

| Option | For | Against |
| --- | --- | --- |
| A. Fixed calendar dates worldwide | Simplest | Spring seed arrives in the southern autumn |
| **B. The season at the gardener's approximate location (recommended)** | Scarcity has a natural cause; uses the Phase 2 season calendar | Tropical and polar regions need their own calendar (W7) |
| C. Random or limited-time drops | Surprise | Pressure to log in; no natural reason; windows may not return |

## Decision 2: what is on the shelf

| Option | For | Against |
| --- | --- | --- |
| A. Everything seasonal | Strongest seasonal feel | A beginner can find an empty shelf |
| **B. An always-available core plus seasonal stock (recommended)** | Beginners can always start; seasons still matter | Needs more founder plants than `annual-01` (W9) |
| C. Everything always, seasonal items cheaper or commoner | Nobody misses out | Little reason to return each season; there is no currency |

Starting values, to tune:

| Stock | Available |
| --- | --- |
| Common annuals (at least 3) | Always |
| Seasonal seed | One full season, about 13 weeks, every year |
| Saplings (shrubs and trees) | Two weeks in spring and two in autumn, every year |

The shelf shows when each item returns. Collected items never expire. Planting out of season is allowed, but growth waits for the season. The Phase 2 spec must make sure that wait can't kill an ungerminated seed through dryness.

## Decision 3: what a sapling is

ADR 0010 rejected a separate sapling stage, so this must fit the six existing stages.

| Option | For | Against |
| --- | --- | --- |
| A. A new `sapling` stage | Familiar word | Reopens ADR 0010 |
| **B. A shrub or tree planted at the start of `vegetative` (recommended)** | No new stage. `biological_age_s` starts at that boundary instead of 0. A sport is still possible, because sports appear after `seedling` (ADR 0017) | Planting needs a starting-age input |
| C. A faster `PACE` gene | No new input | Changes the plant's whole life, and is inherited |

With ADR 0017's annual shares, B skips 15% of the time to first flower: roughly one to two months for a tree that flowers in 6 to 12 months. Shrub and tree shares are not set yet.

## Decision 4: how natural flora exists

| Option | For | Against |
| --- | --- | --- |
| A. Real plant rows, aged by the core | Fully alive | Many rows and catch-ups for plants nobody tends; fails the one-person test |
| **B. Generated on view from a server-held seed, region, week and position; stored only when collected (recommended)** | Nothing to run or store. Everyone in the region sees the same flora, and it can be replayed in tests | Wild plants are scenery: they can't be tended. Changing the generator changes the scene, so it needs a version |
| C. Hand-placed | Full control | Cannot cover the world |

Collecting doesn't remove the plant for others. Each gardener can collect a given find once. This avoids races in busy regions.

## Decision 5: density and fairness

| Option | For | Against |
| --- | --- | --- |
| A. Density from hotspots only | Simple | Regions with few parks are bare |
| B. Density from population or player numbers | Lively cities | Rejected by Colin. A study of Pokémon GO found that its design advantages urban areas ([Colley et al.](https://arxiv.org/abs/1903.12041)) |
| **C. A floor everywhere, small local variance, a capped hotspot bonus, and an equal collecting allowance (recommended)** | Hotspots look lush without giving their gardeners more seed | Several values to tune |

Park data can bring population back in by the side door, because cities may have more listed parks. So the number of hotspots per region is bounded too.

| Value | Start |
| --- | --- |
| Baseline density | 1.0 |
| Local variance | ±20%, never below 0.8 |
| Density inside a hotspot | Up to 2.0 |
| Hotspots per region | 3 to 12; a region with fewer than 3 real places gets generated "wild glades" |
| Collecting allowance | 3 finds a week per gardener, the same everywhere, and it travels with them |

If sparse regions merge (W1), the bounds apply to each original cell.

## Decision 6: who can collect at a hotspot

| Option | For | Against |
| --- | --- | --- |
| A. Only people physically there | Strong sense of place | Excludes many people; safety concerns; needs precise location; rewards GPS spoofing (W3) |
| **B. Anyone in the region, on the virtual map; other regions view only (recommended, Assumption 1)** | Fair and safe; keeps the read-only visiting rule | Distant hotspots can only be admired until the gardener travels |
| C. Anyone, anywhere | Most open | Breaks two settled decisions and removes the point of travellers |

## Decision 7: a bonus for being there

| Option | For | Against |
| --- | --- | --- |
| A. None | Nothing to verify | Loses a pleasant touch |
| **B. A keepsake only: a "gathered in person" mark on the find (recommended, Assumption 2)** | Not worth cheating for, so no strict verification | Small reward |
| C. Better odds or extra finds | Stronger reward | Unfair to those who can't travel; invites spoofing |

For B, the browser asks permission, compares its position with the hotspot, and sends only "at this hotspot". The server stores the mark, not coordinates (Assumption 3). The mark still reveals that the gardener was at that place, so it is opt-in and private by default. Build it last.

## Decision 8: what "slightly better odds" means

| Option | For | Against |
| --- | --- | --- |
| A. More mutations at hotspots | Direct | Breaks ADR 0009's shared rarity budget; surprises stop being rare |
| **B. A richer mix of stock (recommended)** | Uncommon varieties, and seed carrying hidden recessive pieces, turn up more often. Mutation rates are the same everywhere | Needs a reviewed stock list with weights |

Start: 10% of ordinary finds are uncommon, 15% at hotspots. Each hotspot also has a signature plant. It is commoner there but can be found elsewhere in the region.

## Decision 9: where hotspot places come from

| Option | Licence, checked 2026-12-22 | For | Against |
| --- | --- | --- | --- |
| **A. Wikidata, plus hand edits (recommended)** | [CC0](https://www.wikidata.org/wiki/Wikidata:Licensing) for structured data | No licence conditions on reuse | Coverage not yet tested (W8) |
| B. OpenStreetMap | [ODbL](https://osmfoundation.org/wiki/Licence_and_Legal_FAQ): attribution, and share-alike on a derived database made available to others | Likely the fullest coverage | Licence duties to track |
| C. Protected Planet | [No commercial use or redistribution](https://www.protectedplanet.net/en/legal) without permission | Authoritative for reserves | Too restrictive |
| D. By hand only | None | Best quality | Does not scale |

Extract places offline into a reviewed, versioned file when a region opens, as with the gene catalogue. No live map service is called. Leave out private homes and sensitive sites such as burial grounds. Resorts are included, but commercial names need a check before use.

## Decision 10: when it is built

| Option | For | Against |
| --- | --- | --- |
| A. All in Phase 2 | Soonest | Regions don't exist until Phase 4 |
| **B. Seasonal shelf in Phase 2, saplings when the first shrub or tree founder exists, hotspots in Phase 4 (recommended)** | Each part arrives with what it depends on | Hotspots are some way off |
| C. All in Phase 4 | One piece of work | Seasons have less to offer in Phase 2 |

Gardeners have one plant until Phase 3, so in Phase 2 kept seed waits for the plot to be free. Phase 4 is re-scoped when reached, and hotspots should be judged again then.

## Data sketch

Indicative only. No migration is proposed.

- **Reviewed files:** stock list (founder, form, season, weight) and hotspot list (place, type, region, signature plant).
- **Held seed:** gardener, genome, form (seed or sapling), source, region, collected time, planted time, optional in-person mark. A unique find key per gardener makes retries safe. This is the seed bank ADR 0003 anticipated. Planting from shared codes stays a separate question (W6).

## One-person test

- **Seasonal shelf: pass.** One reviewed file, one table and the season calendar Phase 2 needs anyway.
- **Hotspots: pass with limits.** Generated flora needs no background work. The ongoing cost is reviewing places for each region, so open regions one at a time.
- **Fails, and left out:** simulated wild plants, a live map service and strict location checks.

## Recommendation

**1B, 2B, 3B, 4B, 5C, 6B, 7B, 8B, 9A, 10B.**

## Decision

**Accepted by Colin, 2026-12-22, as recommended: 1B, 2B, 3B, 4B, 5C, 6B, 7B, 8B, 9A, 10B.** This includes Assumptions 1 to 3. The starting values are for tuning. Each part is still specified in its own phase before any code is written.

## Consequences

- No existing settled decision changes; `ARCHITECTURE.md` gains two rows (seed seasons, wild flora and hotspots). Phase 1 scope, code and database are unaffected.
- The Phase 2 spec gains the season calendar, shelf, held seed and out-of-season planting. The Phase 4 spec gains wild flora and hotspots.
- Planting gains an optional starting age for saplings.
- More founders must be authored: at least two more common annuals, then a first shrub or tree.
- W7 (tropical and polar calendars), W8 (place data coverage) and W9 (founder range) must close before the parts that need them.
