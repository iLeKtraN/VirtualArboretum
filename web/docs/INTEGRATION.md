# Integration notes for the main team

2026-12-27 · Reference checkout `3c46a5b` · **Proposals only.** F runs independently. No change outside `web/` is needed to evaluate it. Recheck the current main branch before treating this snapshot as a contract.

## Existing inputs

The [page API types](../src/page/api.ts) describe a garden with plant records. The [visible drawing model](../src/drawing/looks.ts) is the boundary for illustration. The following table describes a possible future web adapter. F currently consumes fixtures.

| Available data | Suggested interpretation | Guardrail |
| --- | --- | --- |
| Plant ID, name, kind, spot and place number | Use the public ID for persistent identity and named variation. Use the location for placement. | A rename, reorder or transplant must not create a new silhouette. Avoid numeric coercion of real IDs. |
| Height in centimetres, leaf pairs, fallen pairs, side shoots and flower counts | Derive current visible organs and scale. Convert centimetres to metres once when positioning. | Counts may include partially developed organs. Fallen pairs are included in the grown count. Bud, open, spent and pod counts describe overlapping progression. |
| Visible plant part, branch, bush, droop and browning | Draw visible traits, condition, changes on an individual branch and shrub seasonality. | Preserve nulls. A removed sport can leave a branch with a null part. Keep hidden colour and petal form unknown until visibly expressed. |
| Stage, observation time, condition, troubles and available actions | Display authoritative status and enable only supported actions. | F's seven labels are review frames. The API has its own stages. Frame rate and opening the page must never advance plant state. |
| Weather temperature, rain millimetres, provenance and daylight | Map conditions to art controls only after confirming time interval and meaning. | Weather may be null under glass. The preview's rain values are normalized visual intensities. Do not interpret them as measured rainfall. |

## Placement and identity

**Question for G.** Can the client reconstruct positions from existing numbered places, or must arbitrary locations survive across sessions, devices and replays?

- For a fixed layout, begin with a versioned web mapping from spot and place number to a root, bed or pot. Keep IDs independent from positions. This minimizes dependencies but cannot describe arbitrary park coordinates.
- If the gardener can choose continuous placement, propose that the main team own a stable site identifier, coordinate convention, units, root location and optional container reference. Distinguish planted and natural origin if the simulation needs that distinction. Keep camera pixels and current zoom client-side.
- Agree how existing numbered places map to initial positions, which locations are valid, who resolves collisions and how a deliberate move appears in a historical view. Preserve the old place mapping as a fallback while migrating.
- Acceptance example — refresh, change screen size and reorder the response. A tree's root stays put. A transplant moves the same individual to its new root. Unrelated neighbours retain their earlier positions.

## Botanical development

Use visible data first. Stable stylistic differences can be derived from a public ID without exposing genetic data. Inherited structure, retained pruning scars and faithful replay may require additional visible descriptors. If the current model cannot distinguish them, ask the main team for sample payloads and a definition of the visible phenotype at observation time. Candidate values include crown extent, visible trunk form and persistent branch identifiers. A full simulation branch graph would have greater storage and compatibility costs. Establish what needs to be reproduced before requesting one.

Check a seedling, a shrub asleep and in spring, a cut branch, an unknown flower colour, partial leaf loss and a mature tree. Compare the visible organs in landscape, journal and replay. Never supply hidden alleles to settle an artistic ambiguity.

## Weather and shelter

The trial estimates a crown footprint and a downwind region from root positions, heights and direction. These artistic multipliers change temporary bend and wet load. The percentages in the study are illustrative. They should not govern care prompts, soil moisture, injury or survival.

For richer **visual** weather, ask whether public site conditions can supply observation time, cloud fraction, wind speed, gust speed and direction with defined units and orientation. Use a neutral fallback when absent. Distinguish weather outside a greenhouse from conditions inside it. Lamp glow currently has no energy, growth or scheduling effect.

If shelter is ever meant to change **biology**, the main team should decide whether and how to compute effective light, wind and precipitation over a time interval. The simulation would need to handle missing observations, overlapping crowns, seasonal leaf loss and historical changes, even when the gardener never opens the page. Prefer displaying an authoritative result if one becomes available. Avoid multiplying an already sheltered input a second time. No hail or environmental damage feature is proposed here.

## Integration sequence

1. Compare the current main types and supported cases with the table above. Build fixture-based web adapter tests first.
2. Document concrete missing data, alternatives, compatibility costs and an example acceptance case. Present recommendations to Colin before any cross-boundary implementation.
3. The main team owns approved schema, rules and API work. Incorporate their changes from main into the UI trial and rerun both preview checks and relevant contract tests.
4. Evaluate care, offline behaviour and replay against an isolated trial service only when that integration has been authorized. Keep [open gaps](KNOWN-GAPS.md) visible until verified.
