# 0042. The sky at the gardener's place

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-31 as recommended (1B, 2A, 3A, E1 to E8) · Extends ADR 0031 (real weather) and the environment block of `GET /api/garden`. Built in the back end with migration 0024; the page follows

## Context

The page draws the garden's sky and weather. Since PR 53 the API tells it the time, the hexagon, the moon, day or night, and the hour's temperature and rain. The front end also asked for clouds, wind, gusts, humidity, visibility and the place's time zone. Colin agreed on 2026-12-30 with the review that answered this: yes, as a second step.

That review already settled three things, which this ADR keeps:

- These values are **only for the eye**. No plant lives by them, so no rule and no plant's life changes.
- They are **not stored and never made up**. When the service has no answer the page gets `null`, and draws the sky it chooses for that.
- Rain or snow is told by the temperature, on the page.

What we have today: `OpenMeteo.cs` asks for temperature, rain and drying, for all hexagons in one request, about every 6 hours, up to 92 days back and 16 ahead. The newest answer is held in memory. Open-Meteo offers all the values asked for, by the hour, in that same request ([documentation](https://open-meteo.com/en/docs), read 2026-12-31).

## Decision 1. Which values

| Option | For | Against |
| --- | --- | --- |
| A. The six asked for: cloud cover, wind speed, wind direction, gusts, humidity, visibility | Exactly what was asked | A thin high veil and a low grey lid can both be "100% cloud", and would look the same |
| **B. As A, and cloud cover also for low, middle and high clouds (recommended)** | A pale sun behind high cloud, a coloured sunset, or a dull day can be told apart. Same request, nothing stored | Three more fields, which the front end may not use at once |
| C. As B, and the service's weather code (fog, drizzle, thunder and so on) | Thunder can't be told from the other values | The code can contradict the rain and temperature that plants live by. It can still be added later |

## Decision 2. Which hours

| Option | For | Against |
| --- | --- | --- |
| **A. Only the present hour, as for temperature and rain (recommended)** | Smallest. One rule for the whole block | The sky changes in a step on the hour, unless the page eases from the old value to the new one |
| B. The present hour and the next | The page can move smoothly between two known values | Two of everything, for a change that can be eased anyway |
| C. The coming 24 hours | The page could show a forecast | A new feature that nobody has asked for |

## Decision 3. Where the time zone comes from

The page needs it to show the clock time at the place. Where the sun and moon stand doesn't depend on it.

| Option | For | Against |
| --- | --- | --- |
| **A. Ask Open-Meteo once for each hexagon, and keep the name (recommended)** | No new dependency or service. Works with places that are already set. After that it is known without the network | A migration (0024) and one small extra request for each new place |
| B. As A, but kept only in memory | No migration | Asked again at every start, and unknown while the service doesn't answer |
| C. The library GeoTimeZone (MIT), which looks it up in map data of its own | No request at all | A new dependency, with data that has to be kept up to date |
| D. The time zone of the gardener's device | Nothing to build in the back end | Wrong when the gardener looks at the garden from another time zone |

With A, B or C the page falls back on the device's time zone while the place's is unknown.

## Small rules

| | Rule | Instead |
| --- | --- | --- |
| **E1.** A value for the eye is missing or odd | That value is `null`, and the hour still counts for the plants. Today an odd answer is refused whole, and that stays so only for temperature, rain and drying | One bad visibility would give the plants made-up weather |
| **E2.** The hour isn't in the forecast | The whole `sky` is `null`, while temperature and rain are made up as now | The page can't tell unknown from clear |
| **E3.** Units | Cover and humidity as shares from 0 to 1, wind in metres a second, visibility in metres, direction in degrees **from which** the wind blows (0 is north, 90 east) | Per cent and km/h, as the service sends them |
| **E4.** Which moment | Values for the start of the hour. Gusts are the strongest **within** the hour, so they are read one step later, as rain is | |
| **E5.** Without a place | No `outdoors`, so no sky or time zone, as now | |
| **E6.** The greenhouse's day | Goes on by `Plants:TimeZone`, which must not change. The place's time zone never reaches the plants, notices or shelf dates | |
| **E7.** A hexagon across two time zones | It gets the one at its middle, as it does for the weather | |
| **E8.** Replays and the Journal | They have no sky, since nothing is stored | Storing it for good, in a table that grows by the hour |

## What the API would send

With 1B, 2A and 3A, inside `environment.outdoors`:

```ts
timeZone: string | null;   // "Europe/London"; null while it isn't known
sky: {                     // null when the forecast doesn't know the hour
  cloudCover: number | null;
  cloudCoverLow: number | null;      // up to 3 km, fog too
  cloudCoverMiddle: number | null;   // 3 to 8 km
  cloudCoverHigh: number | null;     // above 8 km
  windMetresPerSecond: number | null;
  windFromDegrees: number | null;
  gustMetresPerSecond: number | null;
  humidity: number | null;
  visibilityMetres: number | null;
} | null;
```

Only new fields, so the page of today keeps working. `CHANGES.md`, the samples and `api.ts` get them in the same pull request, and a request tells the front end.

## Consequences

- **Database:** migration 0024, one new column that may be empty, `dbo.zone.time_zone`. It needs Colin's own go-ahead and isn't part of what was agreed for 0021 to 0023. The rest needs no migration.
- **Privacy:** Open-Meteo already gets the middle of each hexagon, with two decimals. It gets nothing more. The time zone says less about a place than the hexagon stored beside it.
- **The free limit:** the service counts long requests and those with over 10 values as several ([prices](https://open-meteo.com/en/pricing), read 2026-12-31). By that count, one place asked for the longest span four times a day goes from about 31 to about 37 calls, of 10,000 a day. A place looked at often costs about 9. The limit counts by hexagon, not by gardener. What to do with many places is `KNOWN-GAPS.md` W18.
- **Memory:** nine more numbers for each hour of the forecast. The few months held for each place stay small.
- **One person can run it:** no new service, dependency or job.

## Still to be tried with the real service

Trial requests on 2026-12-31, before and while building, were refused, because the daily limit for the shared address of the development machine was used up. So these come from the documentation or are assumptions, and are tried only with a stand-in:

1. How often each value is missing, and how far ahead visibility reaches. E1 and E2 cope with either.
2. That a request with `timezone=auto` gives the name for several places. It is a request of its own: in the weather request it could shift the hours in zones that are half an hour off, and `OpenMeteo.cs` refuses hours that don't start at :00.

If the second fails, the log says "No time zone for a new place yet" and the page uses the device's. The weather isn't affected.

## As built

- `OpenMeteo` reads what plants live by as strictly as before. The rest is read apart from it, so nothing there can spoil an hour for the plants. `Forecast` holds both, and only the first is ever stored.
- `OutdoorEnvironment.SkyAt` gives the sky. The snapshot that the plant core gets doesn't have it.
- `WeatherWatch` asks for time zones after the weather is in order, for up to a hundred hexagons without one, places from before included. If that fails it asks again after an hour.
