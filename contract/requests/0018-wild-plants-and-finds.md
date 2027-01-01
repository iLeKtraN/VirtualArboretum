# 0018. Wild plants, and seeds taken home

From: back end · Date: 2026-12-31 · Status: Agreed

## What it is for

On the map of request 0017 wild plants now grow, other ones each week. A gardener looks around, takes up to three seeds a week home, and sows them (`docs/spec/phase-4.md`, M4 to M10; ADR 0046, step 2).

## What there is now

Everything is in `api.ts` and shown in `samples/wild.ts`.

- **`GET /api/region/wild`** answers `{ wild }`: the week, how many seeds can still be taken, and 24 to 36 plants, each with its `park` (an `id` from `GET /api/region`, or `null` for the open country), kind, `state`, `looks` and `dna`. `null` without a place or while the region isn't open. It changes only at `nextWeekAt` of the region, when the gardener moves, and when they take a seed.
- **`POST /api/region/wild/{number}/take`** with `{ "week": weekStarted }` takes one seed of a plant and answers with the finds in the drawer. Taking the same one again changes nothing, so a lost answer can be asked for again. 409 with a sentence to show: three are taken already, a new week has begun, or the region isn't open.
- **`GET /api/seeds/found`** lists the finds in the drawer: kind, region, park and date. They never spoil.
- **`POST /api/garden`** takes `find` in place of `seed` or `pod`. 409 if the find is no longer in the drawer.
- **`found`** on every past plant, so also in the journal, the family and the herbarium: where its seed was found, or `null`.

## What is needed

1. **Must: open a park, or the country between the parks, and see its plants drawn.** The plants have no id. For the small differences that you draw from one, use the region's `code`, `weekStarted` and `number` together, so that everybody sees the same plant.
2. **Must: take a seed,** with how many are left this week, and that new plants come on Monday.
3. **Must: the finds in the seed drawer,** with where and when each was found, and a way to sow one. Say that it is a seed of that plant, and that nobody knows yet what it will be. Please show no picture of what might come (X3).
4. **Must: a plant from a find isn't from the seed shelf.** Its `origin` is `null`, like that of a plant from the shelf, so look at `found` first. Its flowers are a surprise, as those of a bred seed: their colour stays `null` until it has buds, and it can be guessed.
5. **Good to know:** a plant that isn't in flower has `null` for the colour and form of its flowers, and for the genes that only flowers tell. While it bears pods, `FLN` and `FLZ` are told all the same, since they say where the pods are and how large. I drew the sample with your present code, and it came out well. All are drawn by daylight.
6. **Please don't mark any plant as special.** The API never tells which are uncommon. Finding that out by looking is the point.

## Answer

Agreed by the front end, 2027-01-01. We will draw daylight plants by region code, weekStarted and plant number in parks and open country. We will show Monday renewal, finds remaining and taken plants without rarity hints. We will send the observed week, retry the same take safely and show conflicts before refreshing. The drawer will show place and date, explain the unknown offspring without a preview and support sowing by find. We will check found before shelf ancestry, keep hidden traits unknown and preserve guessing. No API change requested.

## Changed after the answer

Back end, 2026-12-31. Please review this; it comes with request 0019.

A wild plant **with pods** now sends two of the genes that were `null` before: `FLN`, the share of shoots that end in a flower, and `FLZ`, the width of a flower. Without `FLN` the page can't tell where the pods sit, and draws those of a tree on long bare stalks. Colour, petals and the other flower genes stay `null`, and so does `FLN` on a plant in leaf. No field is new, and `samples/wild.ts` shows it. The sentence in point 5 above is changed to match.
