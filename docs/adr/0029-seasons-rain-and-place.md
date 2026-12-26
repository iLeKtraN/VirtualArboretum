# 0029. Seasons, rain and place (Phase 2)

Date: 2026-12-25 · Status: **Proposed**

The first choices for Phase 2. They set its scope and what its spec has to describe. No code is written from this until the choices are made and that spec is approved.

## Context

Already settled:

- Real seasons and day and night, from the gardener's approximate location, gate the plant's own faster clock. They never set its speed (`ARCHITECTURE.md`).
- Precise locations are never stored (ADR 0018).
- What the environment says about the past never changes. A move or a change counts from the hour it happens (ADR 0019).
- Each season has its seeds, and a few common annuals are always there (ADR 0018, for this phase).
- Shelter was put off to this phase (ADR 0008).
- Colin's long-term goal is a garden that waters and feeds itself (KNOWN-GAPS W12). Rain is in Phase 5 today.

What makes this hard:

**Winter.** An annual lives about 27 days on 12 hours of light a day, and there is one living plant at a time. Real winter would leave a gardener in the north with nothing growing for months. Short days alone already matter. Worked out from the sun, if growth simply follows daylight:

| Latitude | Daylight at midwinter | Same life, in midwinter light | Daylight at midsummer | Same life, in midsummer light |
| --- | --- | --- | --- | --- |
| 0 (equator) | 12.1 h | 27 days | 12.1 h | 27 days |
| 34 (Los Angeles) | 9.9 h | 33 days | 14.4 h | 22 days |
| 48 (Seattle) | 8.4 h | 39 days | 16.0 h | 20 days |
| 60 (Oslo) | 5.9 h | 55 days | 18.9 h | 17 days |
| 70 | none | stands still | 24 h | 14 days |

**Water.** A plant asks for water after about 2.5 days (ADR 0020). In a wet month rain could do most of the watering, and in a dry one none.

**Climate isn't only latitude.** Places as far north as each other can have mild wet winters or months of frost, and in the tropics the year is wet and dry rather than warm and cold (W7).

## Decision 1: rain

| Option | For | Against |
| --- | --- | --- |
| A. None until Phase 5 | Nothing to build now | Every plant depends on its gardener for years to come. The road to a self-sustaining garden starts late |
| **B. Simple rain of its own, made up from the climate and a fixed seed (recommended)** | Needs no outside service. The same hour always gives the same rain, so replays and catch-ups stay exact. Can be tested | It may be dry on the page while it rains outside the window |
| C. The real weather, from a service | Rain outside is rain on the plant | Every hour has to be fetched and kept for good, and a gap has to be filled somehow. Tells an outside service where the gardener roughly is. The free service looked at, Open-Meteo, is for non-commercial use only and [promises no uninterrupted service](https://open-meteo.com/en/terms) |

With B, C could still come later: the plant only sees "it rained this much this hour". Weather that travels between regions and carries pollen stays in Phase 5.

## Decision 2: where the climate comes from

| Option | For | Against |
| --- | --- | --- |
| A. Latitude alone | Nothing to choose or load | Wrong for coasts, mountains and deserts |
| **B. A small reviewed file of about eight climates, such as "mild, wet winters" or "tropical, wet and dry". The page suggests one from the place and the gardener confirms it (recommended)** | One page of numbers that one person can check. Answers W7: each climate has its own calendar | Coarse. The gardener has to know which one fits |
| C. A worldwide climate grid | A fair answer everywhere without asking | Rights need care: [CRU CL 2.0](https://crudata.uea.ac.uk/~timm/grid/CRU_CL_2_0_text.html) is for non-commercial science and education, and [WorldClim's download page](https://worldclim.org/data/worldclim21.html) states no licence. A large file for one gardener |

Each climate gives, for every month: the usual temperature by day and night, how often it rains and how long, how fast things dry, and whether frost comes.

## Decision 3: winter

| Option | For | Against |
| --- | --- | --- |
| A. Winter as it is: outdoors only, nothing grows in frost | Truest | For months the arboretum is empty |
| B. Short days only, no frost | Simple. Something always grows | Winter hardly matters. Frost leaves (`FRS`) could never show |
| **C. Two spots: outdoors, with seasons, rain and frost, and a windowsill, which is what every plant has today (recommended)** | Something can always grow. The windowsill is already built, so plants alive today carry on unchanged, their replays included. Shelter becomes a real choice: bring a plant in before the frost, or leave it to the rain | Two spots to explain. A move has to be stored with its hour |

With C, a plant can be moved at any time. On the windowsill there is no rain and no frost, and the light stays as it is now. Outdoors is where a self-sustaining garden can grow in Phase 3.

## Decision 4: the gardener's place

| Option | For | Against |
| --- | --- | --- |
| A. Only the time zone and the hemisphere | Nothing private | Wrong length of day by hours |
| **B. A place rounded to half a degree, about 50 km, from the device or picked by hand. It is rounded before it leaves the device (recommended)** | Sunrise right to within a few minutes. Keeps ADR 0018's promise. Close enough to find a region in Phase 4 | It still says roughly where someone lives, so it is never shown to others |
| C. The exact place | Nothing gained by it here | Breaks ADR 0018 |

It isn't checked in this phase, because a false place gains nothing while nobody else is there. That moves W3 to Phase 4. A change of place counts from the hour it is made.

## Decision 5: what Phase 2 holds

| Option | For | Against |
| --- | --- | --- |
| **A. In three parts, each useful alone: (1) place, seasons, the two spots and frost; (2) rain; (3) the seasonal seed shelf, with at least two more annuals. Still one living plant (recommended)** | Small steps. Everything needed for real time and place | Shrubs, trees and saplings wait for Phase 3 |
| B. The same, and the first shrub | Winter rest and flowering seasons get a plant that uses them | A shrub takes 2 to 3 months to flower, so with one living plant it would hold the only spot. It also needs new care rates (W10) |
| C. Seasons and rain only | Quickest | Nothing new to plant |

Planting from a shared genome code (W6) waits as well: it needs other gardeners to be worth it.

## Small rules to confirm

| # | Rule | Why |
| --- | --- | --- |
| S1 | Rain fills a plant's water up to full and never beyond | Being away in a wet week must not drown it |
| S2 | Rain brings no food | Feeding itself is for Phase 3, with fallen leaves and soil (W12) |
| S3 | A seed that waits for its season doesn't dry out | ADR 0018 asks for it |
| S4 | The page says when frost is coming in the next days, with a notice, and offers to bring the plant in | Frost must never kill without a warning |
| S5 | Frost harms like other stress, over hours and days, and never kills in one night | Fits the bands of ADR 0008 and gives time to act |
| S6 | The page says when it rained, and counts coming rain when it says when water is needed | Otherwise the gardener waters for nothing |

## One-person test

1B, 2B, 3C, 4B, 5A pass: no outside service, one reviewed file, and one new environment adapter that has to pass the same contract tests as the first (ADR 0019). The sun's position is a known formula. The new annuals are work for a designer, not for the running program. 1C fails it, because of the hours that have to be fetched and never missed.

## Recommendation

**1B, 2B, 3C, 4B, 5A**, with S1 to S6.

## Consequences

If accepted:

- The Phase 2 spec is written next (`docs/spec/phase-2.md`), and nothing is built before it is approved.
- `PLAN.md` moves local rain from Phase 5 to Phase 2. Weather that travels stays in Phase 5.
- The environment port gains rain, frost and winter. The core's rules file gets a second version, so G21 has to be met first: each plant records when a new version or a new spot starts to count.
- W7 closes, W3 moves to Phase 4, W6 to Phase 3 or later, and the first step of W12 is taken.
