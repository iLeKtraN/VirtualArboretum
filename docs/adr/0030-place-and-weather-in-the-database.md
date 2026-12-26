# 0030. Place, weather and spots in the database

Date: 2026-12-25 · Status: **Proposed**, for Colin to accept with the pull request

The choices themselves were made in ADR 0029 and in `docs/spec/phase-2.md`. This records how the first part (seasons) is built, and the small rules the spec left open.

## Migration 0015

| Table or column | What it holds |
| --- | --- |
| `spot`, `weather_source` | Lookups: greenhouse and outdoors; made up and Open-Meteo |
| `zone`, `zone_climate` | A hexagon that somebody uses, and twelve months of what is usual there. The climate never changes once it is known |
| `gardener.zone_code` | The gardener's place: the hexagon's number and nothing more |
| `weather_hour` | The weather of each hour that has passed. It can't be changed or deleted |
| `plant_spot` | Where a plant was, and since which hour. A plant without a row has always been in the greenhouse, so every plant from before needs none |
| `plant.rested_hours` | How long its seed has rested |
| Notice kind `frost_coming` | Category care, level important |

## Options: where the weather of passed hours comes from

| Option | For | Against |
| --- | --- | --- |
| **A. Every hour is stored when the plant has to live it, made up or real** | The past can never change, whatever happens to the code or the service later | About 8,800 small rows a year for each hexagon in use |
| B. Made-up hours are worked out again each time, and only real ones are stored | Fewer rows | A later correction to the made-up weather would rewrite past lives, and a real value could still come in for an hour already lived |

A, because rule R20 asks for exactly that.

## Options: where the time a seed rested is kept

| Option | For | Against |
| --- | --- | --- |
| **A. A column on the plant** | The plant state keeps its format, so nothing about a living plant changes | One value of the plant's life stands outside its state |
| B. In the plant state, as format 2 | Everything in one place | A new state format, only for a number that greenhouse plants never use |

A.

## Small rules

- S1. **Rules file, version 2, is a new format.** It adds the lines for rain, frost and the outdoors, and version 1 may not have them. Every other number is the same, and a test lives whole greenhouse lives under both and compares every hour. So G21 stays open for the first version that changes such a life.
- S2. **A resting seed does nothing.** Care is refused with a message and not recorded. The hours it rests don't count in its average condition.
- S3. **Rain wakes a plant that went dormant from drought**, as watering does, once it has fallen enough to lift the plant above dry.
- S4. **Snow waters nothing.** Rain counts only at 0 °C or above, and snow isn't kept to melt later.
- S5. **A move counts from the hour in which it is made.** A second move in the same hour takes the place of the first, and a move back within the hour leaves no trace. A move calls off care notices that are still waiting, since what they say may no longer hold.
- S6. **One frost notice for a cold spell.** A new spell begins when it hasn't frozen, and no such notice was written, for 48 hours. The API looks at plants outdoors every hour for it.
- S7. **The climate is asked for once per hexagon**, for its middle, rounded to about 1 km. The question holds no gardener, plant or key. If the answer fails, nothing is stored.
- S8. The device does the arithmetic for its hexagon and the map is part of the page, so no map service sees where anyone looks.

## What the climate service gave

Asked on 2026-12-25 for the hexagons of seven well-known places from 78° north to 34° south, one of them beside the date line. Every answer came in under 2 seconds and was read without a change. Seasons came out as expected: all year in Singapore, Phoenix, Sydney and Fiji, from April 22 in Seattle, from May 18 in Oslo, never on Svalbard.

It is the average of a large square, not of a weather station in town. Summer days in Seattle came out at about 24 °C, a little cooler than people there would say, and it counts more wet days, most of all in the tropics (about 320 a year in Singapore). So made-up weather is a little cool and rainy. That is accepted: from part 2 it only fills gaps in the real weather.

## Consequences

- Rolling back the API needs the database as it was before 0015: the older version refuses to start with a kind of notice it doesn't know.
- The page grows by a map and the hexagon library, about 190 KB compressed. They load only when a place is set.
- Three new dependencies: `pocketken.H3` with `NetTopologySuite` in the API, and `h3-js` in the page. H3 is needed on both sides, so that the page can send only a number and the API can find the sun above it.
