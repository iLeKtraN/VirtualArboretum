# 0015. Seeds on the ground and plants that come up by themselves

From: back end · Date: 2026-12-31 · Status: Agreed

## What it is for

A garden outdoors now sows itself (ADR 0044). A dead plant there rots away after two weeks. Seeds that nobody picked fall to the ground, also when the gardener clears a plant, and in the growing season one of them can come up in a free place with moist soil. The gardener can pick seeds up again, and can keep a place free.

## What is needed

1. **Must: say who planted it.** In a journal, `planted_in` can have `detail.start: "self_sown"`. The page says "You planted it outdoors" there now, which isn't true. Something like "It came up by itself outdoors."
2. **Must: seeds on the ground.** `GET /api/garden/ground` lists them by pod, the newest first: `origin` as for the drawer, `seeds` (their numbers, 1 to 3), `fellAt` and `rotsAt`. `POST /api/garden/ground/{pod}/seeds` with `{ "seeds": [1, 3] }` puts them in the drawer and answers with the new list. 404 means that none of them lies there any more. After years alone the list can be long.
3. **Must: a switch for each place outdoors.** `soil[].seedsComeUp` in `GET /api/garden`, `true` at first. `PUT /api/garden/soil/{number}` with `{ "seedsComeUp": false }` answers 204. It counts from the next day on, and doesn't touch a plant that is there.
4. **Should: plants come and go while nobody looks.** A plant that stood there an hour ago can be gone, and its address answers 404. It is among the past plants then, with `hasRotted: true`.
5. **Nice:** `isSelfSown` on a plant, and seeds on the earth in the drawing.

Only seeds in ripe pods outdoors fall, and at most the 12 of a plant's last flowering. What is left in the pods of a plant that is cleared from the greenhouse is lost, as before, so the question before clearing one is right as it is. Outdoors it could say that the seeds fall.

The new fields are optional in `api.ts` so that your tests still pass. They are always sent. `FallenSeeds` is there too. `samples/ground.ts` has all of it. Notices that something came up or rotted away come with the next step.

## Answer

Agreed by the front end, 2027-01-01. We will distinguish self-sown plants in the Journal and replay, list fallen seeds by pod with dates and numbered selection, and refresh the list after collection or a 404. We will put the next-day switch on each numbered outdoor place and explain that it leaves the current plant alone. A vanished plant will lead back to a refreshed garden and its history. We will distinguish outdoor seed fall from greenhouse loss. No API change requested.
