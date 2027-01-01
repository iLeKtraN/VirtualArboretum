# 0013. Representative plant templates for environmental vegetation

From: front end · Date: 2026-12-31 · Status: Asked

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
