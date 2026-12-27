# Visual architecture

v1.0 · Code reference `3c46a5b` · Two standalone TypeScript previews share drawing code. Neither entry boots the signed-in application.

## Where to make a change

| Responsibility | Entry points |
| --- | --- |
| Landscape controls, URL, dialogs and navigation | [HTML](../preview/landscape/index.html), [controller](../preview/landscape/study.ts), [styles](../preview/landscape/study.css) |
| Camera, selection, drawing order and frame scheduling | [Landscape](../preview/landscape/scene.ts) |
| Sample population, roots, raised beds, pots and exposure | [Garden](../preview/landscape/garden.ts) |
| Terrain, sky, reflections, weather and enclosure | [Pond](../preview/landscape/pond.ts), [atmosphere](../preview/landscape/atmosphere.ts), [climate](../preview/landscape/weather.ts), [glasshouse](../preview/landscape/glasshouse.ts) |
| Shared painted foliage, trees, woody habits and smaller plants | [Ink](../preview/landscape/ink.ts), [wood](../preview/landscape/wood.ts), [growth](../preview/landscape/growth.ts) |
| Annual comparison, stages and notes | [Controller](../preview/botany/study.ts), [profiles](../preview/botany/profiles.ts), [background](../preview/botany/bank.ts) |
| Annual structure and painting | [Architecture](../preview/botany/architecture.ts), [annual](../preview/botany/annual.ts) |
| Existing journal and sample interfaces | [Looks](../src/drawing/looks.ts), [drawPressed](../src/drawing/plant.ts), [variationOf](../src/drawing/variation.ts), [sample looks](../preview/samples.ts) |

## From sample to painting

1. The botany study takes a profile and a zero-based stage index. `snapshot` combines visible traits with a sample state. The default is index 4, Bloom. Three profiles use numeric IDs 89–91, converted to strings for the journal and annual variation.
2. The landscape creates separate outdoor and greenhouse populations. Outdoors, the three profiles replace matching fixtures. A stage parameter changes these three. Other fixtures retain their own sample states. The greenhouse has its own collection.
3. `variationOf` gives each named feature a repeatable value. The annual renderer draws cubic stems and uses the same curves to locate organ attachments. `shrubFrame` builds woody stems and attached twigs. Trees group painted sprays on shared forks. Branch inspection uses the woody geometry with foliage omitted.
4. The three studied annuals and greenhouse annuals use `drawAnnual`. Other outdoor annuals use the simpler `Growth` renderer. `drawPressed` consumes the sample looks for supported journals. Trees use the [illustrative fallback](../preview/landscape/specimen.ts).
5. The URL can pass `annual` and `stage` between views. `area=greenhouse` selects the enclosure. The camera and weather controls are transient. Reloading a preview does not replay a simulated history.

## Scene coordinates and layers

The painting is composed in 1800 × 1000 design units. `root` maps an outdoor drawing position to a local horizontal plane. `ground` projects the root and scales plant height by depth. The study has no surveyed terrain. The camera fills the viewport, crops the long axis as needed, constrains pan and allows zoom. On phones the sides of the scene may start offscreen. Left and right controls pan the landscape.

Outdoor paint order is sky, cached terrain and pond layers, surface motion and reeds, shadows, depth-sorted specimens, falling material and visitors, illumination, then rain. Focus puts the selected specimen last and reduces the opacity of overlapping foreground plants. Hit regions approximate roots and crowns. Collection provides an independent selection path.

Under glass, `Glasshouse` creates a softened exterior from the pond and trees, plus a cached structure with glazing, paving, beds, pots and hanging plants. Exterior rain draws before the structure and live plants. Pendant glow responds to light. The projected roots and fixtures use the same `containers` and `bedsUnderGlass` data. The current mapping from seed minus 40 to a slot is specific to the sixteen fixtures.

## Motion and cost

- Canvas 2D handles the landscape. The journal uses SVG where supported. Cached background canvases, painted brush stamps and per-plant geometry reduce repeated work. Inspect memory and frame time before scaling.
- The landscape uses requestAnimationFrame with an approximately 32 ms redraw threshold, capped elapsed time and capped device-pixel ratio. This is a scheduling target, not measured device performance. Hidden tabs and open specimen dialogs suspend work. Reduced motion starts paused.
- `Climate` smooths rain, light and airflow. Gusts travel through world coordinates. Wet load builds and drains at different rates. The greenhouse reads zero wet load and a small fraction of outdoor wind. `shelter` returns local wind and rain multipliers for smaller plants. All are display parameters.
- The botany study paints a still pond backdrop and draws animated specimens independently. Stage changes reconstruct the sample. Its breeze is separate from landscape weather.

## Regression checks

[Garden tests](../preview/landscape/garden.test.ts) cover placement examples, woody stability, journals and shelter. [Weather tests](../preview/landscape/weather.test.ts) cover gusts, wet load and pause. [Profile tests](../preview/botany/profiles.test.ts) check identity and visible state. [Architecture tests](../preview/botany/architecture.test.ts) check attachment and stable geometry. Run the [handoff checks](HANDOFF.md#verification) and inspect actual rendered frames. Geometry assertions cannot judge composition, clipping or touch usability.
