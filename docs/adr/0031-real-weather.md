# 0031. Fetching real weather

Date: 2026-12-25 · Status: **Proposed**, for Colin to accept with the pull request

That real weather comes from Open-Meteo, per hexagon and with made-up weather for gaps, was decided in ADR 0029 and in `docs/spec/phase-2.md` (R17 to R24). This records how part 2 is built.

## Options: where a forecast is kept until its hours have passed

| Option | For | Against |
| --- | --- | --- |
| **A. In the API's memory** | No migration, and nothing to clean up. The database holds only what has really passed | After a restart it has to be asked for again. If the service is down just then, those hours are made up |
| B. In a new table | Survives a restart | A migration, and a table whose rows are all replaced four times a day |

A. A running API holds 16 days of forecast, so a service that is down for days changes nothing. Only a restart while it is down is worse off, and then the plant lives on with made-up weather, as the spec allows.

## Small rules

- W1. **When an hour is settled.** The API looks at plants outdoors every hour. An hour that has passed is stored with the newest forecast for it, or made up if there is none. After that it never changes. If two plants in a hexagon come to it at once, the first one counts for both.
- W2. **When it asks.** At start, before anything looks at a plant; every 6 hours; and when a place is set or a plant goes outdoors where no weather is known yet. All hexagons go in one request. After a failure it waits 10 minutes.
- W3. **After the computer was off**, it asks back to the last hour the plant has lived, up to 92 days. At start it tries again every 10 seconds for up to 40 seconds, since a computer that has just started may not be online yet. A request is given up after 15 seconds.
- W4. **The service's hours.** It gives the temperature at a time, but rain and drying for the hour before it. So an hour takes its temperature from its start and its rain and drying from its end.
- W5. **What the service learns:** the middles of the hexagons in use, rounded to about 1 km, and the address of the computer that asks. Never a gardener or a plant. The log never says where, even when a request fails.
- W6. **An answer that can't be right is refused** as a whole: other units, hours that aren't in a row, or weather that doesn't exist on earth. A single hour with a value missing is made up.
- W7. **Snow** shows in the weather line. The drawing shows only frost on the ground then.

## What the real service gave

Asked on 2026-12-25 for four well-known places, 92 days back and 16 ahead. The answer came in the form expected. For Oslo the last 35 hours, 15 days ahead, were missing, which W6 covers. That was a large request and took 20 seconds. The usual one, for a few days, is much smaller.

The service counts requests by internet address. The address that the trials came from is shared with others and had used up its daily 10,000 most of the time. The arboretum itself makes about 4 a day.

## Consequences

- No migration and no new packages.
- Open-Meteo is free only for use that isn't commercial. If the arboretum ever earns money, this has to be paid for or replaced (`OpenMeteo` is the only file that knows the service).
