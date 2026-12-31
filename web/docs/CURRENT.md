# Front-end state at the start of FE.3

Updated 2026-12-31. [Resume instructions](HANDOFF.md) · [Review routes](WORKING-ON-THE-PAGE.md)

## Accepted work

| Milestone | Evidence and behaviour to preserve |
| --- | --- |
| FE.1 and FE.1a | [PR #67](https://github.com/iLeKtraN/VirtualArboretum/pull/67) merged at `4edb3f5`. [0001](../../contract/requests/0001-pruned-heads.md) delivered. Cuts leave stubs, surviving heads keep their numbers, and replacement buds grow fractionally. Replay and Journal use the pod history from [#65](https://github.com/iLeKtraN/VirtualArboretum/pull/65). |
| FE.2 | [PR #69](https://github.com/iLeKtraN/VirtualArboretum/pull/69), implementation `603129f`. Colin accepted all eight [0002 appearances](../../contract/requests/0002-eight-new-looks.md). Keep independent branch traits, still and reduced-motion equivalents, accessible descriptions and silent pod taps. Sun tracking uses approximate solar time when place and daylight are available. |

The FE.2 baseline passed 246 tests in nine files, TypeScript and the production build. Edge checks covered previews and the plant page with intercepted responses. Authenticated garden actions were not tested. The current SVG renderer still reads `looks`. The service already supplies `dna` on garden plants and individual plant responses.

## FE.3 starting sequence

1. Read [0005](../../contract/requests/0005-draw-from-dna.md), [the agreed language](../../contract/plant-language.md) §§1–4 and the decisions in [0004](../../contract/requests/0004-plant-language-followup.md). Inspect [Dna and Plant](../src/page/api.ts), the [garden](../../contract/samples/garden.ts) and [discovered plant](../../contract/samples/plant.ts). Preserve nulls for undiscovered traits. Fall back to `looks` for absent DNA or an unsupported language version.
2. Start with the six reference draws and 19 cases in [plant-language-examples.json](../../contract/plant-language-examples.json). Implement the specified GL-1 deterministic draws, shoot paths, nodes, leaves, branches, tips and head sites. Compare the supplied counts, paths, order, head and stalk numbers, branch heads and stubs exactly. Check geometry within **0.001 cm**. The largest examples omit full shoot arrays. The [trial](../../contract/plant-language-trial.mjs) explains the examples. Keep the shared fixtures unchanged.
3. Cover fractional growth, winter leaf loss, new stems, the mutated branch and its cut, and protected pruning. Sort tips by depth then numeric path. A null `floweringStems` allows no flowering tips. Only use the tip-1 fallback when heads exist and flowering is possible. Keep the same identities at every drawing detail.
4. Reuse [head numbering](../src/drawing/heads.ts) and [pod assignments](../src/page/liveLooks.ts). Check heads 0 and 2 survive cuts of 1 and 3, head 4 stays in place, head 5 emerges, and numbering resets across [two flowerings](../../contract/samples/replay-pods.ts). The [existing tests](../src/drawing/heads.test.ts) cover numbering and pod placement. Full DNA geometry still needs tests.
5. Connect the model through [garden](../src/page/garden.ts), [plant view](../src/page/plant.ts) and [drawing entry points](../src/drawing/plant.ts). Include DNA changes in garden redraw decisions. Retain current observations for visible effects and preserve the Journal's illustration style. Seed packets, historical drawings, herbarium and family still need `looks`.

## Separate work

- [0006](../../contract/requests/0006-tap-one-flower.md) remains agreed. Replay data is delivered. Individual flower selection and targeted pollen submission are FE.4. Keep dry-pod animation separate from seed collection.
- [0007](../../contract/requests/0007-draw-the-sky.md) awaits a front-end answer. The last request number at handoff was 0007. Check the directory again before allocating another.
- [PR #68](https://github.com/iLeKtraN/VirtualArboretum/pull/68) proposed a first tree. Check its current status on main before relying on it. FE.3 can start from the agreed examples.
