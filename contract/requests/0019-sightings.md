# 0019. Something to see, once in each season

From: back end · Date: 2026-12-31 · Status: Agreed

## What it is for

Once in each season there is something special to see in the region for two weeks: a meadow all in flower, a slope of red, a very old tree, the first flowers of the year (`docs/spec/phase-4.md`, M9; ADR 0046, 6B). Everybody in the region sees the same one. It gives nothing but the sight, and nothing is lost by missing it: it returns next year, on other days and perhaps in another park.

## What there is now

Everything is in `api.ts` and shown in `samples/sighting.ts`.

- **`GET /api/region/sighting`** answers `{ sighting }`, which is `null` most of the time: its name, a sentence about it, the park it is in, when it ends, and 1 to 12 plants to draw.
- **`PUT /api/region/sighting/note`** with `{ text }` notes it in the gardener's journal while it lasts. `text` can be `null`, and a second note replaces the first. 409 once it is over.
- **`GET /api/sightings`** lists those in the journal. `PATCH` and `DELETE /api/sightings/{id}` change and remove one, also years later.
- **A new notice, `sighting`,** in the new category `wild`, with `plantId: null`. It stands in the list only and is never sent to a device, whatever the gardener chooses for devices.

## What is needed

1. **Must: a scene that draws all its plants together,** as a meadow, a slope, one large old tree, or a few shrubs in a cold landscape. `code` says which. How it looks is yours, and it may be the most beautiful picture in the region. For one you don't know yet, draw its plants side by side. As in request 0018, use the region's `code`, `startedAt` and `number` in place of an id.
2. **Must: a sign of it on the region's map,** at its park, while it lasts.
3. **Must: note it in the journal,** with or without words, and a place where the noted ones are listed. They belong to no plant.
4. **Should: the notice leads to the scene.** Once it is over, to the journal's list.
5. **Should:** for the category `wild`, don't offer device notices as if they would come.

## Answer

Agreed by the front end, 2027-01-01. We will compose the plants together by daylight for the meadow, slope, old tree and winter shrubs, and show unknown scenes side by side. The shared drawing key will combine region code, startedAt and plant number. We will mark the park until endsAt and link the list notice to the active scene or, after expiry, the sightings journal.

Gardeners can save the sighting with or without text, replace the note, and review, edit or remove saved entries independently of any plant. We will refresh on expiry or conflict and omit wild from device choices. No API change requested.
