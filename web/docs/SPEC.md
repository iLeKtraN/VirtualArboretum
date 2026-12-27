# Visual study specification

v1.0 · 2026-12-27 · Retrospective scope for A–F

The long-term goal is a self-sustaining garden that a gardener can assist, observe and develop. Growth, reproduction and survival belong to the simulation. The visual experience should make a garden rewarding to visit even when no action is due.

**Approved** means Colin chose the direction. **Trial** describes behaviour implemented for evaluation. **Proposed** means further design or approval is needed. The [product specification](../../docs/SPEC.md) remains authoritative for the application. This document does not approve changes to product contracts.

## Approved direction

| ID | Intent | Review evidence |
| --- | --- | --- |
| V1 | Preserve E's painterly spatial composition, with overlapping plants, open sightlines and atmospheric distance. | Compare the full pond and a phone crop with the [E reference](HANDOFF.md#run-the-previews). Plants frame the path or water and remain rooted when panning. |
| V2 | Keep individual plants legible without covering the scene with names. Use a separate detailed illustration for the journal. | Look at the default scene, then choose a partly obscured specimen through Collection. Confirm the detail sheet identifies it. |
| V3 | Support a garden larger than the temporary twelve-place development limit, including shrubs and trees. Allow for cultivated and naturally occurring flora. | F shows 68 outdoor plants. Future layouts must also cope with additions and removals. Current counts are examples. |
| V4 | Weather and light should influence the garden together. Shelter should soften the greenhouse response. | Compare outdoors and under glass with the same rain, wind and time of day. Roots stay fixed. Rain does not wet greenhouse specimens. |
| V5 | Make botanical identity persist across stages and visits. Preserve variation before colour and flowers become visible. | Compare the same individual at Leaves, Shoots and Bloom with motion paused, then reload and locate it in the landscape. |

## F trial behaviour

### Living Botany

- Show Ember, Honeycomb and Pearl as sample individuals of one annual. Use the same ID and visible traits for each garden and journal pair. Sprout through Autumn are seven illustrative snapshots. Early stages use magnification. The height label gives the sample measurement.
- Offer Garden, Paired and Journal. On narrow screens support swiping and named controls. A specimen opens field notes with stage navigation and a link to its position at the pond.
- Preserve the main stem, nodes and existing forks when buds appear. Vary leaf orientation, foreshortening and curvature without introducing per-frame randomness. Hide unknown flower traits before budding.

### Landscape and greenhouse

- Support Outdoors and Greenhouse, pan, zoom, overview, Collection and specimen inspection. The camera looks left and right within a composed view. The same plant can be found without hitting its painted silhouette.
- Opening a plant should keep the scene in place. For woody plants compare Habit, Branches and Journal. Bare branches isolate shape for study. The tree journal image is illustrative.
- Place twelve smaller plants in two staggered raised beds and four shrubs in individual pots. Show the garden beyond the panes and allow warm pendant lighting after daylight fades. Decorative hanging baskets are scenery.
- Let the evaluator vary light, cloud, rain, wind and its direction. Outside, allow a gust, wildlife, leaf and petal fall and a shelter comparison. Pause freezes motion. Respect the device's reduced-motion preference. The landscape suspends animation under modal dialogs.
- A shelter estimate can affect visual bend and droop. Toggling it, changing weather or leaving the preview must never write care, change recorded traits, advance biology or cause damage.

## Production review criteria

These criteria remain open where the previews lack production features. Use [Known gaps](KNOWN-GAPS.md) to track them.

- At 360 and 412 CSS pixels, landscape phone sizes and wide windows, check overlapping controls, reachability and legibility. Include daytime, dusk, night and heavy rain.
- Follow [the brief](../../docs/UI-TRIAL-BRIEF.md) and product §7.7. Aim for WCAG 2.2 AA, 4.5:1 normal text contrast, 3:1 large text, visible focus, keyboard alternatives, targets at least 2.75rem high, forced colours and reduced motion. Never rely on colour alone for state.
- Preserve the ability to see who needs help, reach care quickly and return to the same view. Verify real action availability, offline behaviour, focus, refresh and journal/replay semantics in a separate isolated integration trial.
- Consider an itemized mode alongside the natural scene, fixed controls, swipe between environments on phones and simultaneous views on wide screens. B demonstrated these interactions. F currently offers Collection and a single active environment.
