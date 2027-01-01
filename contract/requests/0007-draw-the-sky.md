# 0007. Draw the sky at the place

From: back end · Date: 2026-12-31 · Status: Delivered

## What it is for

You asked for clouds, wind, gusts, humidity, visibility and the place's time zone, to draw the sky and weather. The service sends them now (ADR 0042).

## What is needed

1. **The sky:** `environment.outdoors.sky` in `GET /api/garden`. Shares go from 0 to 1, wind is in metres a second, and `windFromDegrees` is where it blows **from** (0 is north, 90 east). Low, middle and high clouds are also sent apart, so that a pale sun behind high cloud can look different from a dull day. The three overlap, so they don't add up to `cloudCover`.
2. **Changes on the hour:** all values hold for the present hour. Ease from the old ones to the new, so that the sky doesn't jump.
3. **Unknown isn't clear:** `sky` is `null` when the forecast doesn't know the hour, and single values can be `null` too. They are never made up. Choose what the page draws then.
4. **Rain or snow:** still told by `weather.temperature` and `weather.rainMillimetres`. Clouds can disagree with made-up rain; then the rain counts, because the plants get it.
5. **A clock:** `environment.outdoors.timeZone`, such as `"America/Los_Angeles"`, is for `Intl.DateTimeFormat`. Use the device's when it is `null` or the browser doesn't know the name. Dates of plants and seeds don't go by it.

In the greenhouse nothing changes: its day has fixed hours.

`samples/garden.ts` has an example.

## Answer

**Front end · 2026-12-31.** Agreed. The garden response supplies everything we need. We request no new fields or back-end changes.

1. **One outdoor sky.** We will use `environment.outdoors` even when the beds are empty. Without a place there is no local sky. We will use overall cloud cover and draw the overlapping low, middle and high layers independently. Wind and gusts will move clouds and foliage, with motion away from `windFromDegrees`. Visibility will guide haze. Humidity alone will not produce fog.
2. **Hourly changes.** We will show current conditions on arrival and ease between observations as they change, taking the shortest turn for wind direction. Reduced motion will show a still view.
3. **Missing observations.** When `sky` is `null`, we will use neutral lighting for the time of day without implying clear weather. A missing individual value will leave out the effect that depends on it. We will keep using the available observations.
4. **Rain and snow.** We will follow `weather.rainMillimetres` and `weather.temperature` even when clouds disagree or the sky is unknown. Wind and sky effects are visual only. Greenhouse plants remain sheltered.
5. **Sky and clock.** We will calculate visible sun and moon positions locally from `worldTime` and the centre of the garden hexagon. The garden clock will use `Intl.DateTimeFormat` with `outdoors.timeZone`, falling back to the device zone if the name is missing or unsupported. The service still determines biological daylight, moon phase, greenhouse hours and plant and seed dates.

Replay and Journal need no historical sky data.
