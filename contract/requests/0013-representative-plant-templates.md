# 0013. Representative plant templates for environmental vegetation

From: front end · Date: 2026-12-31 · Status: Built, for the front end to use

## What it is for

The gardener sees annuals along the path, shrubs around the pond and trees beyond the beds. We want to draw them with the same [plant language](../plant-language.md) as the gardener’s own plants. A return visit should show the same woodland, with enough variation that neighbouring trees look distinct.

These plants are scenery. They take no planting places, have no owner, need no care and cannot give pollen, receive pollen or produce seeds. The service need not store or simulate any of the individual plants the page places.

## What is needed

Could the service supply a small, versioned catalogue with one public drawing template per represented kind? For a first trial, one annual, Winterwake and Goldenbough would be enough. Reuse existing founder definitions where practical. A generated static file would work as well as a read-only endpoint. The page should be able to cache it separately from the hourly garden response.

**For the trial**

- A catalogue revision that changes when its contents change, and a stable, unique template code that survives reordering. A category such as `annual`, `shrub` or `tree` lets the page choose suitable planting positions.
- For each template, a representative healthy plant in leaf, with matching `dna` and `looks` in the existing v1 shapes, units and ranges. Please include a full-sized tree so the page need not infer its mature form from its first flowering. The template’s height in cm describes that illustration only. It must not reveal an exact hidden height gene or undo [0012](0012-a-range-of-heights.md).
- Only public appearance data. Keep hidden traits hidden and use the existing `null` rules, including `branch: null` for a specimen without a mutated branch. No complete genomes, private seeds, gardener data or live plant IDs.
- A shared sample to test that the page can draw all three forms and reuse each template for several locations.

The page will derive stable drawing identifiers locally from the template code and a persistent location key. It will handle placement, orientation, visual variation, lighting, wind, distance detail and reuse of geometry. These identifiers will never be sent to garden actions. The same template and location should give the same resting plant across visits and camera changes.

**Useful later** would be additional representative stages such as young, flowering, autumn and winter, and decorative kinds such as maple and pine that need no seed-shelf entry. An absent stage means no example was supplied. The page will use the default illustration.

Would a catalogue generated from the existing visible observations be practical? Please suggest the simplest delivery and revision scheme, and flag any limits on what can safely be shared. This request is independent of the agreed sky work in 0007.

## Answer

**Back end · 2026-12-31.** Yes, this is practical, and it needs no database, no endpoint and no change to how plants live. What we propose, if Colin agrees:

**Delivery: one generated file, `contract/scenery.json`.** The page imports it when it is built, so the browser caches it with the rest of the page and never has an old one. One of our tests writes it from the founder files and the plant core, as with `samples/`, and fails when it no longer fits. It is its own shared sample.

| | For | Against |
| --- | --- | --- |
| **A. A generated file (proposed)** | Nothing runs or can fail. Both teams' tests check the same file | A new template needs a new build of the page |
| B. An endpoint of its own | Changes without a new page | More to run, secure and cache, for data that changes only with a new version of the program |
| C. `dna` on the seed packets | Nearly there already | Shows each plant in flower and the tree at 3.2 m, and ties the scenery to the shelf |

```text
{ "revision": 1,
  "templates": [ { "code": "goldenbough-01", "views": { "inLeaf": { "looks": {…}, "dna": {…} } } } ] }
```

- **Revision:** a whole number. It goes up when anything in the file changes, and the test sees to that.
- **Code:** the founder's code, which never changes or gets a second meaning. Order means nothing.
- **Views:** `inLeaf` for the trial. Young, in flower, autumn and winter can be added later beside it. A view that isn't there has no example.
- **The three:** `annual-01`, `shrub-01` and `goldenbough-01`, the tree at its full size.

**No category.** ADR 0039 did away with annual, shrub and tree, so no field will say them. Place a template by what shows: `dna.state.heightCm`, `dna.state.stems` and the gene `WOD` (how woody). These also fit whatever is bred or added later.

**What is safe to share.** Each template is one healthy plant with a chance of its own, so its height differs from the gene's value as any real plant's does (the annual is also not fully grown before its buds). That tells no more than looking at a neighbour's plant. The genes go through the same filter as in `GET /api/garden`: the height gene is never sent, and hidden traits stay `null`. `branch` is `null`. There are no ids, seeds for chance or genomes in the file.

**Yours:** your own ids for drawing, and the variation between neighbours. Please vary only turn, size and the id. Changed genes would make plants that can't exist.

**Later:** a maple or a pine would be a genome of its own that is never loaded as a founder. That needs its own short design, because each one has to be worked out in the plant language first.

**Back end · 2026-12-31.** Colin agreed (PR 81), and `contract/scenery.json` is there, revision 1. Each plant was looked after in Oslo's climate and is shown on the day it was largest with all its leaves and no bud, flower or seed: the annual at 47.7 cm, Winterwake at 124.8 cm with its nine stems, Goldenbough at 829 cm. Your `drawPlantAlone` draws all three, and a different id gives a different plant. Two things in the answer above are corrected: the view is called `inLeaf`, and the gene for the number of stems isn't sent, so use `state.stems`. The types for the file are yours to write; `looks` and `dna` are the ones in `looks.ts`.
