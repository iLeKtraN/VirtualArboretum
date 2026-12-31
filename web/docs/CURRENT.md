# Front-end state after FE.4 implementation

Updated 2026-12-31. [Resume instructions](HANDOFF.md) · [Review routes](WORKING-ON-THE-PAGE.md)

## Accepted work

| Milestone | Evidence and behaviour to preserve |
| --- | --- |
| FE.1 and FE.1a | [PR #67](https://github.com/iLeKtraN/VirtualArboretum/pull/67) merged at `4edb3f5`. [0001](../../contract/requests/0001-pruned-heads.md) delivered. Cuts leave stubs, surviving heads keep their numbers, and replacement buds grow fractionally. Replay and Journal use the pod history from [#65](https://github.com/iLeKtraN/VirtualArboretum/pull/65). |
| FE.2 | [PR #69](https://github.com/iLeKtraN/VirtualArboretum/pull/69), implementation `603129f`. Colin accepted all eight [0002 appearances](../../contract/requests/0002-eight-new-looks.md). Keep independent branch traits, still and reduced-motion equivalents, accessible descriptions and silent pod taps. Sun tracking uses approximate solar time when place and daylight are available. |

## FE.3 generation accepted

[0005](../../contract/requests/0005-draw-from-dna.md) uses the [v1 rules](../../contract/plant-language.md) and [0004 clarifications](../../contract/requests/0004-plant-language-followup.md). [Geometry](../src/drawing/geometry.ts) builds the resting plant in cm with [GL-1 draws](../src/drawing/draws.ts). [Head slots](../src/drawing/heads.ts) protect assigned pods. Tip order is depth then numeric path. Branch heads stay on the mutated shoot.

[Live observations](../src/page/liveLooks.ts) carry DNA and pod assignments into both views and their redraw comparisons. [SVG projection](../src/drawing/dnaDrawing.ts) applies droop, stem habits and light after generation. Current effects still come from observations. Missing or unsupported DNA, seed packets, replay, herbarium, family and pressed Journal illustrations keep their previous drawing paths. Keep `looks` and `bush`.

299 web tests in 11 files passed, including six exact draws and all 19 shared examples. The 16 detailed examples supply 243 shoots checked to 0.001 cm. The three largest omit shoot coordinates. Both TypeScript checks and the production build passed. Browser checks used preview fixtures. Authenticated actions and large-plant rendering performance remain untested.

## FE.3a accepted

[Resting geometry](../src/drawing/restingPlant.ts) caches six recent models. Pose and opening changes reuse attachments. Growth, branch size, flowering and protected cuts invalidate them. The garden reuses unchanged SVGs while refreshing actions and labels. [Foliage](../src/drawing/canopy.ts) groups ordinary blades by depth and lighting, with lobes in close-up. Leaves with interactive traits stay individual. [Stalks](../src/drawing/stalks.ts) reserve space in head order including cuts. The accepted engine and contract are unchanged.

308 tests pass, including all six draws and 19 cases at 0.001 cm. TypeScript and production build pass. On the same headless Edge host the median warm redraws fell from 38.0/40.8/50.1 ms to 6.1/6.4/9.3 ms for the large shrubs and tree. A four-tile row fell from 132 to 20.6 ms. With fresh flowering numbers the same row took 73 ms. The branch change is subtle at tile size. Close-up flower bounds can still overlap. No physical phone or authenticated actions tested. See [review procedure](WORKING-ON-THE-PAGE.md#fe3a--dense-foliage-and-redraws).

## FE.4 ready for review

[0006](../../contract/requests/0006-tap-one-flower.md) and [ADR 0041](../../docs/adr/0041-one-flower-at-a-time.md) govern pollen. The [picker](../src/page/flowerPicker.ts) highlights the live head, disambiguates overlapping 44 CSS pixel targets and offers a native list. The plant page links to [the pollen form](../src/page/pollen.ts) with the [exact selection](../src/page/flowers.ts). The same form accepts a donor first. Only `openFlowers.forPollen` authorizes a recipient. A conflict returns to the refreshed plant with the service explanation. Dry pods still respond locally and seed collection remains separate.

313 tests across 12 files, both TypeScript checks and production build passed. Edge checks with intercepted responses covered mobile touch, keyboard, reduced motion, a successful retry, a branch conflict, an empty recipient list, stale links, animated refresh and flowering reset. See [manual checks](WORKING-ON-THE-PAGE.md#fe4--one-flower-at-a-time). No real pollination or physical phone was used.

## Separate work

- [0007](../../contract/requests/0007-draw-the-sky.md) awaits a front-end answer. The last request number at handoff was 0007. Check the directory again before allocating another.
- [PR #68](https://github.com/iLeKtraN/VirtualArboretum/pull/68) proposed a first tree. Check its current status on main before relying on it. It was open during FE.3 verification.
