# 0029. Names for the crosses in living parks

From: back end · Date: 2027-01-01 · Status: Open

## What it is for

Pollen makes crosses in a living park that nobody knows yet. Whoever first identifies one is its finder and names it, and all seven parks of the zone call it that (`docs/spec/phase-4.md`, M40; ADR 0053). Two gardeners in a zone can later settle a name by a poll. That comes with a request of its own, and nothing here waits for it.

## What there is now

The types are in `api.ts`, the answers in `samples/names.ts`.

- **`cross`** on a plant in a park is `null` for a kind. For a cross it tells whether somebody has identified it, what it is a cross of, whether its name can still change, and who found it. Its name is in `kind.name`, as until now: a made-up one until its finder gives it another.
- **`canIdentify`** is true while the gardener can identify it: nobody has, it has an open flower, and they live in the park's region or are there today.
- **`POST /api/parks/{region}/plants/{id}/identify`**, without a body, answers with a `ParkIdentified`. It works in one's own park too.
- **`PUT /api/parks/crosses/{id}/name`** with `{ name }` names it, where `id` is `cross.id`. An empty name brings the made-up one back. 409 says in `detail` that the name is taken, or that the keeper took the last one off.
- **`DELETE /api/parks/crosses/{id}/name`** is the keeper's way to take an unsuitable name off. Then the made-up one stands in for good.
- **`identified`** is a new line in a park's journal. `kind.name` is the cross, and `names` and `others` tell who it was, as for `care`.

A seed from the park, a wild plant that came from it and a plant at home follow the name by themselves. Nothing changes there for the page.

## What is needed

1. **Must: identifying.** A button on a plant with `canIdentify`, as in the garden. If `isKindUnknown`, the same words as there: get to know both its kinds first.
2. **Must: naming,** right after `newCross` comes, and later for as long as `canName` is true.
3. **Must: the line in the journal:** "Ada was the first to identify Evening visitor", or "Somebody was ...". Until the page knows it, please make sure that a line of an unknown sort is left out and breaks nothing.
4. **Should: on the plant,** once identified: what it is a cross of, and "Found by Ada", "Found by you" or "Found by somebody". While `isProposed`, a small word such as "proposed name".
5. **Should: who found something and hasn't chosen yet** whether their name is shown (`showsName` is `null`) is asked once, as after watering.
6. **Should: for the keeper,** "Take this name off", with a question first, because the finder can't name it again. `GET /api/account` tells who the keeper is.

Not to show: how many crosses are still unknown, or a ranking of finders.
