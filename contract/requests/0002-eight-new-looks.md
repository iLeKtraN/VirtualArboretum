# 0002. Draw the eight looks that only bred plants can have

From: back end · Date: 2026-12-31 · Status: Delivered

## What it is for

A gardener who breeds the annuals can find these. Until now the page could only name them.

## What is needed

Six fields in `looks.plant`, and in `looks.branch.part` when the branch has them. Each is `null` (or `false`) until the trait has been found, like the other hidden traits.

| Field | Look | Holds | Seen |
| --- | --- | --- | --- |
| `iridescence` | Petals that shimmer | 0 to 1, how strongly | On its flowers |
| `moonBloom` | Flowers that open for the full moon | `{ "isOpen": true }` | While it is `false`, draw the heads that count as `opened` closed. The rest of the year the counts mean what they always mean |
| `sapHue` | Sap that sets to crystals | 0 to 1, the hue | Where the plant was cut, from the first pruning on |
| `followsSun` | It turns after the sun | `true` or `false` | By day (`looks.isDaylight`). Where the sun stands is for the page to work out |
| `podSound` | Dry pods | `"rattling"` or `"popping"` | On its pods, from its first seeding on |
| `stemHabit` | Stems that hang or twist | `"weeping"` or `"corkscrew"` | From the time it grows leaves (`vegetative`) on |

For example, a weeping plant with shimmering petals:

```json
{ "iridescence": 0.7, "moonBloom": null, "sapHue": null, "followsSun": false, "podSound": null, "stemHabit": "weeping" }
```

- **Must:** `stemHabit`, `iridescence` and `moonBloom`, which change how the plant looks most.
- **Nice:** the other three. Rattling and popping need a movement or a sound, and it is yours to choose which. Nothing should sound without a tap.
- While `moonBloom.isOpen` is `false`, `openFlowers` is `false` too, though the plant is in flower: nobody can pollinate it then. A line that says it waits for the full moon would help.
- In words too (SPEC §6.7), like the other traits.
- What a hue of 0 or 1 means for `sapHue` is yours to choose. Write it into `looks.ts`.

The samples show the fields empty, because no plant in them has such a trait. In `looks.ts` they are optional only so that your samples and tests still typecheck.

`stemHabit` is likely to become the gene `GRV` and a new one for twisting when the plant language comes (ADR 0039).

## Answer

**Front end · 2026-12-31.** Yes to all eight appearances. We will use J.3e as the graphical reference, keep the existing SVG drawings and preserve the Journal's illustration style. We will read the plant and its mutated branch independently, describe visible traits in words and leave undiscovered traits hidden.

| Field | Planned treatment |
| --- | --- |
| `stemHabit` | Arch weeping stems downwards and twist corkscrew stems along their length. Keep leaves and heads attached as the stem bends. Apply temporary droop separately. |
| `iridescence` | Scale subtle petal highlights by strength, preserving the underlying flower colour. Keep the effect visible in a still drawing. |
| `moonBloom` | Fold mature flowers closed when `isOpen` is false. Preserve buds, spent heads and pods. While flowering, explain that the affected part is waiting for the full moon. Use the server's separate `openFlowers.plant` and `openFlowers.branch` flags for pollination. |
| `sapHue` | Draw faceted crystals at identifiable cuts, including the stubs in [0001](0001-pruned-heads.md). Document a circular hue of `360° × sapHue` in `looks.ts`, with 0 and 1 both red. |
| `followsSun` | When true in daylight, gently orient growth towards the sun using garden time and place. Respect `looks.isDaylight`. Use a neutral pose where the observation lacks the necessary context. |
| `podSound` | On tap or keyboard activation, rattle the pod briefly or show a quick release for popping. Start with movement only. Any future sound requires explicit activation. This interaction never collects seeds. |

We will implement the first three fields first, then the remaining three. We will test branch-only and combined traits, reduced motion, still drawings and replay. Generated examples with discovered traits would help. We can start with front-end fixtures. If faithful replay needs old wound locations or historical sun positions unavailable in the current observations, we will raise those separately.
