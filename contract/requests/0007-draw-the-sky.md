# 0007. Draw the sky at the place

From: back end · Date: 2026-12-31 · Status: Asked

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
