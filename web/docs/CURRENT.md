# Front-end state after FE.5c acceptance

Updated 2026-12-31. [Resume instructions](HANDOFF.md) · [Review routes](WORKING-ON-THE-PAGE.md)

## FE.6 integration notes

Colin accepted FE.5c at `2744269`. No spatial renderer has been integrated into the production page. FE.5 includes main through #84 (`aee2be8`), the new soil types and samples, and the weather texture fix. See the [branch instructions](HANDOFF.md#start-the-next-thread-here).

**Weather texture policy resolved.** [PageFiles.cs](../../src/VirtualArboretum.Api/PageFiles.cs) sets `default-src 'self'`. The original renderer generated five blocked `data:` PNGs. The same three cloud masks and two precipitation tiles now ship as [local PNGs](../src/page/weather) referenced by [sky.css](../src/page/sky.css). Vite emits separate hashed files. Keep `assetsInlineLimit: 0`. Under the unchanged API header, the built page loaded all five with zero policy violations in Edge at 360 and 1366 px using intercepted sample responses. The [environment runner](../scripts/verify-environment.mjs) now checks the same header and decodes the textures. A live API deployment was not tested.

| Integration area | Behaviour to carry forward |
| --- | --- |
| Garden and layout | [GardenView](../src/page/garden.ts) owns the current response, minute and visibility refresh, movement and care. Reuse one authoritative snapshot. Keep plant identity by public ID and root placement by spot and number. Map outdoor 1–4 left to right at the back and 5–8 in front. Preserve all four greenhouse places and [clearance decisions](#greenhouse-clearance-decisions). |
| Soil | [Request 0014](https://github.com/iLeKtraN/VirtualArboretum/blob/aee2be8/contract/requests/0014-show-the-soil.md) is **Asked**. #84 provides `Garden.soil` and samples on main. Show empty-place moisture in words as well as visually. Make the optional field required when consuming it. Join by number, handle eight entries or none without a map place. Soil food, leaf cover and slower drying are daily observations. Moisture changes hourly. Earth tone, litter and a drying explanation are optional. Do not infer biological shade from rendered shadows. |
| Plants and selection | Use [liveLooks](../src/page/liveLooks.ts), [restingPlant](../src/drawing/restingPlant.ts) and [geometry](../src/drawing/geometry.ts). Convert cm to world metres once. Preserve shoot paths, protected cuts, branch heads and flower numbers through level-of-detail changes. Use [FE.4 eligibility and overlap handling](#fe4-accepted) for picking. Keep native choices for touch and keyboard. |
| Surroundings | [Scenery revision 1](../../contract/scenery.json) supplies only healthy in-leaf templates. Keep local scenery IDs separate from gardener plants, actions and pollen targets. The trial maple and pine are visual references and have no corresponding contract templates. |
| Sky and weather | Keep [astronomy](../src/page/atmosphere.ts) tied to the H3 centre and service time. Derive 3D light directions before the panorama projection. Use [WeatherField](../src/environment/weather.ts) once per outdoor scene. Preserve service phase, daylight, precipitation and provenance, independent greenhouse hours, missing data and reduced motion. Keep the 2D wind amplification out of 3D. |
| Spatial reference | In j3e inspect `web/preview/spatial/main.ts`, `world.ts`, `placement.ts`, `inspection.ts`, `gestures.ts`, `light.ts`, `clouds.ts` and `celestial.ts`. Review dependencies and licences before porting. Preserve Focus, optional Natural and the 90,000-piece walk as comparison points. The trial reports 12/12 reference views and 32 walks at 73.5–74.5 FPS on its host. Remeasure with production data. |

## Accepted work

| Milestone | Evidence and behaviour to preserve |
| --- | --- |
| FE.1 and FE.1a | [PR #67](https://github.com/iLeKtraN/VirtualArboretum/pull/67) merged at `4edb3f5`. [0001](../../contract/requests/0001-pruned-heads.md) delivered. Cuts leave stubs, surviving heads keep their numbers, and replacement buds grow fractionally. Replay and Journal use the pod history from [#65](https://github.com/iLeKtraN/VirtualArboretum/pull/65). |
| FE.2 | [PR #69](https://github.com/iLeKtraN/VirtualArboretum/pull/69), implementation `603129f`. Colin accepted all eight [0002 appearances](../../contract/requests/0002-eight-new-looks.md). Keep independent branch traits, still and reduced-motion equivalents, accessible descriptions and silent pod taps. Sun tracking uses approximate solar time when place and daylight are available. |

## FE.3 generation accepted

[0005](../../contract/requests/0005-draw-from-dna.md) uses the [v1 rules](../../contract/plant-language.md) and [0004 clarifications](../../contract/requests/0004-plant-language-followup.md). [Geometry](../src/drawing/geometry.ts) builds the resting plant in cm with [GL-1 draws](../src/drawing/draws.ts). [Head slots](../src/drawing/heads.ts) protect assigned pods. Tip order is depth then numeric path. Branch heads stay on the mutated shoot.

[Live observations](../src/page/liveLooks.ts) carry DNA and pod assignments into both views and their redraw comparisons. [SVG projection](../src/drawing/dnaDrawing.ts) applies droop, stem habits and light after generation. Current effects still come from observations. Missing or unsupported DNA, seed packets, replay, herbarium, family and pressed Journal illustrations keep their previous drawing paths. Keep `looks` and `bush`.

299 web tests in 11 files passed, including six exact draws and all 19 shared examples. The 16 detailed examples supply 243 shoots checked to 0.001 cm. The three largest omit shoot coordinates. Both TypeScript checks and the production build passed. Browser checks used preview fixtures. At FE.3, authenticated actions and large-plant rendering performance were untested. See subsequent benchmarks below.

## FE.3a accepted

[Resting geometry](../src/drawing/restingPlant.ts) caches six recent models. Pose and opening changes reuse attachments. Growth, branch size, flowering and protected cuts invalidate them. The garden reuses unchanged SVGs while refreshing actions and labels. [Foliage](../src/drawing/canopy.ts) groups ordinary blades by depth and lighting, with lobes in close-up. Leaves with interactive traits stay individual. [Stalks](../src/drawing/stalks.ts) reserve space in head order including cuts. The accepted engine and contract are unchanged.

308 tests pass, including all six draws and 19 cases at 0.001 cm. TypeScript and production build pass. On the same headless Edge host the median warm redraws fell from 38.0/40.8/50.1 ms to 6.1/6.4/9.3 ms for the large shrubs and tree. A four-tile row fell from 132 to 20.6 ms. With fresh flowering numbers the same row took 73 ms. The branch change is subtle at tile size. Close-up flower bounds can still overlap. No physical phone or authenticated actions tested. See [review procedure](WORKING-ON-THE-PAGE.md#fe3a--dense-foliage-and-redraws).

## FE.4 accepted

[0006](../../contract/requests/0006-tap-one-flower.md) and [ADR 0041](../../docs/adr/0041-one-flower-at-a-time.md) govern pollen. The [picker](../src/page/flowerPicker.ts) highlights the live head, disambiguates overlapping 44 CSS pixel targets and offers a native list. The plant page links to [the pollen form](../src/page/pollen.ts) with the [exact selection](../src/page/flowers.ts). The same form accepts a donor first. Only `openFlowers.forPollen` authorizes a recipient. A conflict returns to the refreshed plant with the service explanation. Dry pods still respond locally and seed collection remains separate.

313 tests across 12 files, both TypeScript checks and production build passed. Edge checks with intercepted responses covered mobile touch, keyboard, reduced motion, a successful retry, a branch conflict, an empty recipient list, stale links, animated refresh and flowering reset. See [manual checks](WORKING-ON-THE-PAGE.md#fe4--one-flower-at-a-time). Colin accepted FE.4 at `54461ec` after testing the Netlify demo (`frontend/fe4-mobile-demo`, `dfd4ed8`) on a phone. Overlap choices and the simulated insect conflict worked. The demo used local data. Live pollen submission remains unverified.

## FE.4a Goldenbough accepted

Main at `f2d3af9` includes #71, #70 and #72. [0008](../../contract/requests/0008-grow-on.md) and [0009](../../contract/requests/0009-greenhouse-height.md) are delivered. All 330 tests, both TypeScript checks and production build passed. All 22 examples match, using 0.001 cm where coordinates are supplied. The new ages have structural expectations only. Both branch heads stay on `1/6.0`.

[Review procedure](WORKING-ON-THE-PAGE.md#goldenbough-review). The initial shelf hold was lifted after FE.4b. The renderer shows simple blades for nine-leaflet foliage. The crown hides the trunk and auto-fit masks growth. The two greenhouse samples fit the proposed clearance at rest. The 180 cm tile has 0.3 CSS px right margin on the test phone viewport. The live picker selected flower 12 and each structural branch flower 1 with fixture data. At 360 px the busiest tested head centres yielded 6, 10, 13 and 17 choices. The last menu exceeds the viewport. No physical phone, live pollen submission or spatial transplant tested.

Headless Edge 159 on this host. Median fresh / cached SVG redraws including layout in ms were 2.5 / 1.8, 7.7 / 6.7, 8.5 / 6.2, 20.5 / 12.9 and 46.4 / 22.2 in ascending height. The mixed row cost 78.2 / 34.6 ms and four mature trees 137.3 / 64.2 ms. The mature pose change completed 37.6 redraws per second. Preserve existing identities when simplifying distant foliage or shortening the overlap menu.

## FE.4b Goldenbough accepted

[Compound leaves](../src/drawing/canopy.ts) follow LFN, including even counts. A distant silhouette replaces small blades. [Projection](../src/drawing/dnaDrawing.ts) separates the mutated branch, reduces occlusion, scales the tree with height and reuses the last SVG per cached compound plant. Generation rules and flower identities are unchanged. The [picker](../src/page/flowerPicker.ts) sorts all 44 px hits by distance and shows four at a time with Previous and Next. Keep the native list and eligibility checks.

335 tests, both TypeScript checks and the production build passed. All 22 reference examples passed at 0.001 cm where coordinates are supplied. The five static views fit at 360 × 740 and 1366 × 900. The phone-sized test reached all 14 choices in the mature cluster. Its menu took 294 CSS px vertically. The dense selection path and the final keyboard choice matched the intended pollen target.

Three Edge 159 runs pooled per [review procedure](WORKING-ON-THE-PAGE.md#goldenbough-review). Median fresh / cached ms by height were 1.3 / 0.6, 4.1 / 2.1, 6.2 / 2.7, 14.8 / 6.0 and 34.0 / 6.2. Mixed row 51.2 / 9.1 and four mature 103.3 / 17.2. Mature motion delivered 56.8–62.2 callbacks/s. Full row rebuilds still exceed a frame. Colin successfully tested the selection trial on a physical phone and accepted FE.4b at `19ea317`. [Request 0010 in PR #73](https://github.com/iLeKtraN/VirtualArboretum/pull/73) advises the back end that Goldenbough is ready for shelf release. Request 0011 in [PR #74](https://github.com/iLeKtraN/VirtualArboretum/pull/74) is implemented in the shared packet wording. Sapling availability follows the supplied date, with a general head start in weeks. Woody plants can be shrubs or trees. No spatial layout changes.

## Contract review

- [0007](../../contract/requests/0007-draw-the-sky.md) agreed in #76. Delivered in FE.5 through FE.5c.
- [0012](../../contract/requests/0012-a-range-of-heights.md) uses one formatter for the shelf, planting forms, packet image labels and Journal hints. Only the illustration uses the packet’s first-flower height. Live and past plants retain measured heights. All 348 tests, TypeScript and production build passed. Edge accessibility snapshots matched visible ranges on all nine shelf and nine planting packets.

## FE.5 accepted

Based on main at `d6c7e8e`. PR #81 retired the exact guess-help height. [0013](../../contract/requests/0013-representative-plant-templates.md) delivered revision 1 in #82. All three `views.inLeaf` draw with stable local variation in tests. Use state height and stem count plus WOD for placement. Vary only local ID, size and rotation. Scenery stays out of the live bundle.

[Atmosphere](../src/page/atmosphere.ts) derives visible light from world time, SunCalc and the H3 centre. Civil time is for the clock alone. The service supplies moon phase and each bed's biological daylight. [GardenSky](../src/page/sky.ts) keeps a single sky above the outdoor grid even when empty. The minute refresh eases observations for the same place, with immediate updates after gaps of five minutes or for reduced motion. The greenhouse keeps its own light. Missing total cover suppresses direct sun, moon and stars. Temperature and precipitation still govern rain, frost and snow.

361 tests including the 22 generation examples, both typechecks and the production build passed. Edge checked ten scenarios at 360 and 1366 px, including sky-only refresh with focus and SVG retention. The sample's Phoenix zone differs from its Seattle-area H3 centre. Preserve both values as supplied.

## FE.5a accepted

Based on FE.5 at `b47d18c`. The compact sky draws on j3e's cloud washes, lit edges and atmospheric perspective. Three seeded masks now ship as static assets. Three ridge outlines are cached. High cloud transmits more direct light than a low bank. The source follows the brighter visible body. The outdoor bed receives a wash and each illustrated plant gets a directional tint. Keep the filter off soil, labels and greenhouse plants.

364 tests, both TypeScript checks and the production build passed. Edge checked 15 sample scenes at 360 and 1366 px, with reduced motion at 360. Three paired runs compared warmed GardenSky construction plus first show (60 repetitions) and show on an existing instance (10 refreshes per repetition). Median of the run medians went from 2.5 to 1.3 ms for construction and from 0.20 to 0.07 ms per refresh. These are detached DOM timings, excluding cold mask generation, layout and paint. Compressed JS and CSS grew by about 1.1 kB combined.

## FE.5b accepted

[WeatherField](../src/environment/weather.ts) is independent of rendering. FE.6 can use one per outdoor scene. Start with `observation(outdoors)`, call `observe` on changes, `advance` once per frame in seconds and `flow(east, north)` at each root in metres (j3e X, −Z). Apply `windResponse(plant)` to the bounded bend components. Integrated east/north displacement moves cloud layers. Hourly peak wind bounds the simulated travelling pulses. Gust timing is illustrative. Dormancy, leaf loss, emerging leaf size and woodiness affect movement. The server owns seasonal state.

[GardenMotion](../src/page/gardenMotion.ts) demonstrates the calculations in the outdoor grid at up to 30 updates per second. Rain and snow crossfade in 7 seconds, wind and frost stiffness change over 15, and mist and clouds over 35. The soil crust follows observed freezing immediately. Calm dry conditions stop updates. Reduced motion settles to a still view. Only the 2D adapter knows about tile positions. The greenhouse is sheltered.

374 tests including all 22 generation examples, TypeScript and production build passed. FE.6 targets the full 3D garden based on preserved j3e. Keep 2D for the Journal and fallback. No live service test yet.

Physical phone review of the revised mist and thaw presets went well, but wind was hard to see. The 2D projection now amplifies movement with a 9° limit. Keep this adjustment out of FE.6. At 360 CSS px, 17 seconds of simulated motion at 30 Hz gave the review tree 2.6 px peak-to-peak in Breeze, 5.2 in Gusts and 3.9 in Reverse, previously 0.6, 1.2 and 0.9. Roots stayed fixed and Calm was still. Live Edge checks passed at 360 and 1366 px. Colin successfully retested the stronger wind on a physical phone and accepted FE.5b.

## FE.5c environment verification

Accepted by Colin. The following measurements describe the 2D fallback and local fixtures.

[Reproduction](WORKING-ON-THE-PAGE.md#fe5c-environment-review) · FE.5b `30ac14c` · j3e `0a60f86`. Benchmark timings preceded #84 and the same-origin texture fix. Its new soil data is outside these measurements. Keep these biological rules separate from atmospheric rendering.

Kyoto at five corresponding times with approximate weather presets. The grid shows warm first light, cloud layers, reduced ridge visibility in fog and a cool moonlit sky. At dawn both discs can appear because the panorama spans east and west. The spatial camera frames one direction. Carry depth-dependent fog, darker rain clouds, irregular precipitation and wet-ground reflections forward from j3e. At 360 px the Goldenbough label wraps mid-word. Independent phone testing applies to FE.5b behaviour only.

Headless Edge 159. Values are milliseconds through layout. Entry is the median of three fresh pages. Refresh gives median / p95 over 72 updates, with a fresh response one minute later each time. Freezing gives median / maximum over 12 changes across 0°C. Layout and sustained motion ran separately on the same desktop.

| Viewport and outdoor plants | Entry | Refresh | Freeze and thaw |
| --- | ---: | ---: | ---: |
| 360 × 740 mixed | 228.5 | 4.3 / 7.1 | 7.3 / 8.1 |
| 360 × 740 eight mature trees | 434.0 | 15.9 / 18.4 | 203.1 / 239.2 |
| 1366 × 900 mixed | 193.2 | 4.0 / 5.9 | 6.8 / 9.3 |
| 1366 × 900 eight mature trees | 413.1 | 16.2 / 20.6 | 193.3 / 215.1 |

Each 17-second gust and shower run gave 24.8 weather style updates/s with browser callback intervals of 13.6 ms at p95 and none above 34 ms. Reduced motion gave zero style updates. This excludes entry and weather switches. Interrupting precipitation preserved both layer opacities. Focus, empty beds, missing sky with rain and greenhouse separation passed. All 374 tests including the 22 shared plants, both typechecks and production build passed.

The dense fixture exceeded a 60 Hz frame at p95 on refresh. Freezing replaced all eight mature plant groups even when their inner SVG was identical. Separate ground frost and frost-sensitive leaf effects from the resting geometry in FE.6. Profile spatial entry and rendering independently. No live API or device timings.

## Greenhouse clearance decisions

Colin approved [0009](../../contract/requests/0009-greenhouse-height.md). Read `environment.greenhouse.ceilingCm` (180 cm inclusive), retain the 150 cm warning and show the service explanation for refused moves. The spatial layout still needs one specimen per bench and pendant lights over the central aisle.

In j3e at `0a60f86`, call `world(60000)` and inspect centre pots 4, 13, 22 and 31 in that order. At x ±202 cm and z 270/680 cm, soil elevations are 104.6, 112.3, 118.1 and 116.3 cm. Test a 125 cm crown radius including foliage. At the outer edge the roof is 369.2 cm high. Subtract 6 cm for framing, soil elevation and 60 cm for upright leaves or flowers above the stem. Limits are 198.6, 190.9, 185.1 and 186.9 cm. The low lamps at 254.1 cm intersect the first and third test volumes. Check side planting, sway and actual crown shape with both [tree samples](../../contract/samples/tree.ts).
