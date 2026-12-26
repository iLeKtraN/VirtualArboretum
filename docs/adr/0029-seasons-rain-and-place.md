# 0029. Seasons, rain and place (Phase 2)

Date: 2026-12-25 · Status: **Accepted** 2026-12-25 (Colin): 1D, 2D, 3D, 4C, 5A, S1 to S6

The first choices for Phase 2. They set its scope and what its spec has to describe. No code is written from this until the choices are made and that spec is approved.

**Changed the same day after Colin's answers.** Colin suggested real weather, kept per zone and shared, with made-up weather when the service is down; asked about a worldwide grid; suggested a greenhouse for cold winters; and accepted about 50 km and Decision 5. The recommendations for 1 to 4 are new.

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

## Decision 1: rain and weather

| Option | For | Against |
| --- | --- | --- |
| A. None until Phase 5 | Nothing to build now | Every plant depends on its gardener for years to come. The road to a self-sustaining garden starts late |
| B. Made-up weather only, from the climate and a fixed seed | Needs no outside service. The same hour always gives the same weather | It may be dry on the page while it rains outside the window |
| C. Real weather only | Rain outside is rain on the plant | A gap in the service would stop every plant |
| **D. Real weather, fetched once per zone, kept and shared by everyone in it; made-up weather for hours that are missing (Colin's idea, recommended)** | Rain outside is rain on the plant, and nothing stops when the service does | Both have to be built. One outside service to watch |

How D works:

- **Fetching.** The program asks about four times a day for each zone that has a plant outdoors. One request covers the past days and the forecast. Open-Meteo allows [10,000 calls a day and 300,000 a month](https://open-meteo.com/en/pricing) for free, which is about 2,500 zones. Its [forecast reaches 16 days ahead and it can fill in up to 92 past days](https://open-meteo.com/en/docs), so a few weeks with the computer off leaves no gap. The port needs 14 days ahead.
- **Keeping.** Coming hours may change with each forecast. An hour is fixed for good when it has passed, even if better data comes later, because a plant may have lived by it (ADR 0019).
- **Missing hours.** They are made up from the zone's climate and a fixed seed, so that they too are the same every time. When the service is back, real weather goes on from there.
- **No averaging.** The weather at the middle of the zone counts, hour by hour. An average over a large area or a long time turns every storm into days of drizzle.
- **The plant's side.** It is told only how much it rained, how fast things dry and whether it froze.

What to watch: the free service is [for non-commercial use, without a promise that it is never interrupted](https://open-meteo.com/en/terms), and asks to be credited (CC BY 4.0). If the arboretum ever earns money, it needs the paid plan or another source. The Norwegian weather service is a possible second one: [CC BY 4.0, also with no guarantee](https://developer.yr.no/doc/TermsOfService). The service sees the middle of the zone and the address of the arboretum's computer, and nothing about gardeners. None of these services has been tried yet.

Weather as part of the game, which carries pollen between regions, stays in Phase 5.

## Decision 2: where the climate comes from

The climate is what is usual in a place. It is needed for missing hours, and to know when each season's seeds are due.

| Option | For | Against |
| --- | --- | --- |
| A. Latitude alone | Nothing to choose or load | Wrong for coasts, mountains and deserts |
| B. A small reviewed file of about eight climates that the gardener picks from | One page of numbers that one person can check | Coarse. The gardener has to know which one fits |
| C. A worldwide grid stored in the arboretum | A fair answer everywhere without asking | A large file for a few zones, and rights need care: [CRU CL 2.0](https://crudata.uea.ac.uk/~timm/grid/CRU_CL_2_0_text.html) is for non-commercial science and education, and [WorldClim's download page](https://worldclim.org/data/worldclim21.html) states no licence |
| **D. A worldwide grid asked once for each new zone, and the answer kept (recommended)** | As C, without the file. NASA's POWER data covers the world at [about 50 km](https://power.larc.nasa.gov/docs/services/), needs no account and is [CC BY 4.0](https://power.larc.nasa.gov/llms.txt) | A new zone can't be set up while that service is down. The spec has to check that it tells how often it rains, not only how much |

Drawbacks of any such grid: a cell has one climate, so a cell with a coast and a mountain is right for neither, and small islands can count as sea. That is acceptable for a plant that also gets the real weather.

This answers W7: each zone has the seasons its own temperature and rain give it, so the tropics can have a wet and a dry season.

## Decision 3: winter

| Option | For | Against |
| --- | --- | --- |
| A. Winter as it is: outdoors only, nothing grows in frost | Truest | For months the arboretum is empty |
| B. Short days only, no frost | Simple. Something always grows | Winter hardly matters. Frost leaves (`FRS`) could never show |
| C. Outdoors, and a windowsill with today's conditions | Something can always grow | Room for one or two plants, so Phase 3 would need another place |
| **D. Outdoors, and a greenhouse with today's conditions (Colin's idea, recommended)** | As C, and it has room for more plants later. Shelter from frost, drought and storms is what a greenhouse is for | Two spots to explain. A move has to be stored with its hour |

With D:

- The greenhouse has lamps and gives the conditions every plant has had so far: 12 hours of light all year, no rain and no frost. It has to have lamps, because by daylight alone a life at 60 degrees north would take twice as long in midwinter and stand still at 70. **Plants alive today are simply in the greenhouse and carry on unchanged, their replays included.**
- It is there in every climate, not only in cold ones.
- A plant can be moved in or out at any time.
- Both spots stay worth choosing. Outdoors has rain and long summer days, and is where a self-sustaining garden can grow in Phase 3. The greenhouse is safe, but every drop of water comes from the gardener.

## Decision 4: the gardener's place

| Option | For | Against |
| --- | --- | --- |
| A. Only the time zone and the hemisphere | Nothing private | Wrong length of day by hours |
| B. Coordinates rounded to half a degree, about 50 km | Simple | Cells get narrower towards the poles. A second geography beside the hexagons of Phase 4 |
| **C. Only the number of a hexagon in the world grid, worked out on the device (Colin's idea, recommended)** | No coordinates are sent or stored at all. One geography for weather, climate and later the regions. Everyone in a hexagon shares its weather | A map library on the page and one on the server |
| D. The exact place | Nothing gained by it here | Breaks ADR 0018 |

The grid is H3, already the candidate for the regions. Its size 4 has hexagons about 45 km across (1,770 square kilometres on average, 288,122 in the world). Larger regions can be put together from them, so W1 stays open for Phase 4. The libraries are `h3-js` for the page and `pocketken.H3` for the server, both Apache 2.0.

It still says roughly where someone lives, so it is never shown to others. It isn't checked in this phase, because a false place gains nothing while nobody else is there. That moves W3 to Phase 4. A change of place counts from the hour it is made.

## Decision 5: what Phase 2 holds

| Option | For | Against |
| --- | --- | --- |
| **A. In three parts, each useful alone: (1) place, seasons, the two spots and frost, with made-up weather; (2) real weather; (3) the seasonal seed shelf, with at least two more annuals. Still one living plant (recommended)** | Small steps. Everything needed for real time and place | Shrubs, trees and saplings wait for Phase 3 |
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

1D, 2D, 3D, 4C and 5A pass, with one condition: **nothing may stop when an outside service does.** That is why the made-up weather is built first and real weather is added to it. The work that comes back is keeping up when a service changes or closes. One small table holds the weather, at about 8,800 rows a year for each zone. The sun's position is a known formula.

## Recommendation

**1D, 2D, 3D, 4C, 5A**, with S1 to S6.

## Decision

**Accepted by Colin, 2026-12-25: 1D, 2D, 3D, 4C, 5A**, and S1 to S6.

## Consequences

- The Phase 2 spec is written next (`docs/spec/phase-2.md`), and nothing is built before it is approved.
- `PLAN.md` moves local weather from Phase 5 to Phase 2. Weather that travels stays in Phase 5.
- `ARCHITECTURE.md` lists the two outside services and the two map libraries, and that the arboretum runs without the services.
- The environment port gains rain, frost and winter. The core's rules file gets a second version, so G21 has to be met first: each plant records when a new version or a new spot starts to count.
- W7 closes, W3 moves to Phase 4, W6 to Phase 3 or later, and the first step of W12 is taken.
