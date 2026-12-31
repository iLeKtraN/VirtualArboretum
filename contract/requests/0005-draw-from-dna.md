# 0005. Build the plants from their genes

From: back end · Date: 2026-12-31 · Status: Asked

## What it is for

The API now sends every plant in the garden in the plant language, so that the page can build it without knowing what kind of plant it is.

## What is needed

- `plants[].dna` in `GET /api/garden`, and `plant.dna` wherever one plant is answered, is what section 1 of [the language](../plant-language.md) says. Draw from it when you are ready. `looks` stays, `bush` included, until you no longer read it.
- The type is `Dna` in `web/src/page/api.ts`. `genes` is a plain record there; make it stricter if you like.
- `samples/plant.ts` is new: a plant with spent heads cut (`pruned` is 7) and a hidden trait that was found, which you asked for in 0004.

## Small things the text left open

Say so if one doesn't suit you. Nothing reads them yet.

1. **Hidden traits.** Which keys they have and what stands in them is a new table at the end of section 2. A trait that needs several genes has one key of its own, such as `FRM: "weeping"`, because sending a single piece would tell what is hidden.
2. **Today's colours.** `LCH` and `LCT` are 99 and `BKC` is 27, read off the Journal's drawing. If you would rather have other hues for today's green and brown, name them now: from the first plant that is stored with these genes on, a change needs a new catalogue version.
3. **Evergreens.** A plant that keeps some leaves in its rest has `leafSize` 1 all winter and only `leavesFallen` changes. There is none yet.

## Not there yet

Seed packets, replays, the herbarium and the family tree have `looks` only. Ask when you want to build those from genes too.

## Answer

