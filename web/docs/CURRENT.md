# Front-end state after FE.3 implementation

Updated 2026-12-31. [Resume instructions](HANDOFF.md) · [Review routes](WORKING-ON-THE-PAGE.md)

## Accepted work

| Milestone | Evidence and behaviour to preserve |
| --- | --- |
| FE.1 and FE.1a | [PR #67](https://github.com/iLeKtraN/VirtualArboretum/pull/67) merged at `4edb3f5`. [0001](../../contract/requests/0001-pruned-heads.md) delivered. Cuts leave stubs, surviving heads keep their numbers, and replacement buds grow fractionally. Replay and Journal use the pod history from [#65](https://github.com/iLeKtraN/VirtualArboretum/pull/65). |
| FE.2 | [PR #69](https://github.com/iLeKtraN/VirtualArboretum/pull/69), implementation `603129f`. Colin accepted all eight [0002 appearances](../../contract/requests/0002-eight-new-looks.md). Keep independent branch traits, still and reduced-motion equivalents, accessible descriptions and silent pod taps. Sun tracking uses approximate solar time when place and daylight are available. |

## FE.3 ready for review

[0005](../../contract/requests/0005-draw-from-dna.md) uses the [v1 rules](../../contract/plant-language.md) and [0004 clarifications](../../contract/requests/0004-plant-language-followup.md). [Geometry](../src/drawing/geometry.ts) builds the resting plant in cm with [GL-1 draws](../src/drawing/draws.ts). [Head slots](../src/drawing/heads.ts) protect assigned pods. Tip order is depth then numeric path. Branch heads stay on the mutated shoot.

[Live observations](../src/page/liveLooks.ts) carry DNA and pod assignments into both views and their redraw comparisons. [SVG projection](../src/drawing/dnaDrawing.ts) applies droop, stem habits and light after generation. Current effects still come from observations. Missing or unsupported DNA, seed packets, replay, herbarium, family and pressed Journal illustrations keep their previous drawing paths. Keep `looks` and `bush`.

299 web tests in 11 files passed, including six exact draws and all 19 shared examples. The 16 detailed examples supply 243 shoots checked to 0.001 cm. The three largest omit shoot coordinates. Both TypeScript checks and the production build passed. Browser checks used preview fixtures. Authenticated actions and large-plant rendering performance remain untested.

## Separate work

- [0006](../../contract/requests/0006-tap-one-flower.md) remains agreed. Replay data is delivered. Individual flower selection and targeted pollen submission are FE.4. Keep dry-pod animation separate from seed collection.
- [0007](../../contract/requests/0007-draw-the-sky.md) awaits a front-end answer. The last request number at handoff was 0007. Check the directory again before allocating another.
- [PR #68](https://github.com/iLeKtraN/VirtualArboretum/pull/68) proposed a first tree. Check its current status on main before relying on it. It was open during FE.3 verification.
