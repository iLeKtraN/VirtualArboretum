# 0003. Settle the six front-end questions for plant language v1

From: front end · Date: 2026-12-31 · Status: Answered by the back end, waiting for Colin

## What it is for

A gardener should recognise the same plant in the garden, close up and after pruning. A tap on a flower should reach the correct head. Large or unusual plants should remain usable on a phone.

**Front-end recommendation for [the draft, section 6](../drafts/plant-language.md#6-open-points-for-both-teams).** Support ADR 0039's split. The back end resolves life, visible genes, discovery and losses. The page builds shape from the public ID, GL-1 and current state. Keep the Journal's style and its existing `looks` reader. Fall back to `looks` for an unknown language. J.3e is a visual reference only. Its profiles, private development key and server-built geometry are superseded for this purpose.

## What is needed

### 1. Are the visible genes sufficient?

**Yes for the first ten forms. Keep all 19 new section 2 fields.** The sketch does not exercise WOD or PTN directly. The finished page needs WOD for stem material and PTN for the petal count. Keep FLD for the arrangement of petal layers. Agree on how to round inherited LFN and PTN (suggest nearest whole, halves up, including even leaflet counts). Do not add all 87 earlier candidates. Revisit petal shape and independent branch taper only when matched examples show a need.

The gaps concern current state. Please specify these in the written rules and samples before freezing v1.

- Use `heightCm` throughout. At zero nodes emit no node geometry. A null `branchesFrom` disables lateral shoots. A partial terminal node extends by its fraction. Apply `leafSize` and `droop` as pose inputs, with zero leaf size hiding leaves. Define how `fallenLeafPairs` and LVS combine without subtracting loss twice, and which main-stem leaves a lateral replaces. A hidden gene stays null. Preserve the legacy view when required shape data is unavailable.
- Keep existing stem bearings stable as more stems emerge. Dividing by the current stem count moves earlier stems. Prefer a fixed angle per additional stem, e.g. 137.507764° × (stem number − 2) plus the named bearing variation. Scale only the emerging stem by its fractional progress. This avoids disclosing final BAS.
- Define the attachment of the mutated shoot, its visible gene overrides and the retained stub. Supply a stable public part path if it cannot be derived uniquely. Document one-based paths versus zero-based angular slots. Use the actual perturbed child tangent for its transverse frame and a defined fallback at 90° where projection can vanish.

### 2. How many shoots?

**Target 640 shoots, 3,072 internodes and 4,096 leaf sites for one inspected plant in the first device trial.** These are independent test loads with headroom, not established phone limits or biological maxima. Count a compound leaf once here and charge its leaflets separately below. Keep the draft's three lateral orders. Allow distant plants to use much less detail. Bound evaluation before expanding every descendant of extreme gene combinations.

I ran the supplied trial at main `4b4bc5b` for all ten examples with 32 IDs each. Keep the example UUID prefix and replace its last twelve digits with zero-padded decimal 1 through 32. Count each axis once and each interval between successive points once. These are independent maxima across IDs.

| Form | Shoots | Internodes | Leaf sites | Flower tips |
| --- | ---: | ---: | ---: | ---: |
| Winterwake | 277 | 697 | 1,295 | 199 |
| Broad tree | 425 | 1,047 | 1,814 | 0 |
| Conifer | 428 | 1,116 | 3,295 | 0 |
| Weeping tree | 524 | 2,551 | 2,540 | 0 |

The published first ID gives 319 shoots for the broad tree and 375 shoots with 2,755 leaves for the conifer. A 512-shoot ceiling already loses part of one weeping tree. The trial generates geometry data. It does not measure interactive frame time.

### 3. Which shoot bears which head?

**Accept [0001](0001-pruned-heads.md) for numbering.** Use `(plantId, flowering, headNumber)`, with zero-based `headNumber = pruned + i` for remaining ordinal i. For pruned = 2 and buds = 3.4 draw heads 2, 3, 4 and 40% of 5. Removing 2 leaves 3–5 in their original places. A replacement gets the next unused number, 6. Reset numbering only at the next flowering. Keep a cut stub where its site is known.

**For individual taps, agree on a stable binding.** FLN selects candidate tips. The authoritative counts determine how many heads exist. At first formation assign each new head to the first free eligible tip in numeric path order (compare numeric components, so 2 precedes 10). Keep that assignment for the flowering even when an earlier path becomes eligible. If tips run out, define extra numbered stalk slots at a retained tip, with the first main tip as fallback. Never assign a head to a removed branch. Confirm how a sport's heads are distinguished.

Counts alone cannot recover past assignments on a fresh device. For exact taps request a compact visible list per flowering with head number, shoot path, one-based stalk slot, current state and optional public pod ID (null when no linked pod is visible). Include visible cut sites if stubs are desired. No coordinates or private seeds. This costs storage and payload per head. A cheaper v1 keeps the current plant/branch actions and aggregate rendering, deferring exact head selection. Do not infer a pod from pollen arrival order or equate a decorative capsule with a harvestable pod. Today's pollination action targets plant or branch only. A new per-head action would need its own agreement.

### 4. Is a synchronous SHA-256 acceptable?

**Yes, conditionally.** Keep GL-1 byte-for-byte. Prefer native Web Crypto with cached, bounded batches outside the animation loop. If profiling shows the asynchronous calls dominate recursive generation, allow a small reviewed synchronous implementation in a worker with licence and origin recorded. Avoid maintaining a handwritten hash just to save lines. Cache by language, canonical lower-case UUID, exact part string and purpose. Compare unrounded U using strict less-than.

All four published integers reproduced in Node. Require C# and browser parity for those vectors, nested paths, reordered traversal and threshold equality. Use the same compact UTF-8 JSON and unsigned big-endian extraction. Never hash per animation frame.

### 5. Are the places and colours right? Which three first?

**Keep tip, node, bark, underside and foot.** Treat bark as the shoot surface, including green stems where eligible. Define underside in the resting pose so growths stay attached in wind. A leaf edge or vein is a tissue pattern. It needs no sixth shoot location yet. Reserve future support for coexisting growths at a site. A single word per place can select only one type in v1.

Keep LCH and LCT as the leaf base and tip hues and BKC separately for bark. Use 0° ≡ 360°, interpolate along the shortest hue arc and choose increasing hue for a 180° tie. Equal endpoints give a uniform leaf. Keep a named default palette for saturation and brightness. Do not infer a hidden hue or replace existing flower colour. Consider achromatic controls later.

| Priority | Feature | What it tests |
| --- | --- | --- |
| 1 | Leaf colour gradient | Tests the two hues on simple and compound leaves with no extra organs. |
| 2 | Swollen or club-shaped stems | Tests SWL and SWP on a tapered axis. Define the width of the swelling and a positive minimum radius. |
| 3 | Hanging lanterns | Tests underside attachment, stable numbers, density and optional discovered glow. An ornamental lantern must never count as a flower or pod. |

### 6. What may a plant cost?

**Start with a 50,000-triangle ceiling for one inspected plant, 5,000 for a nearby neighbour and 500 for a distant silhouette.** These are proposed client budgets for testing, never catalogue validation rules. Share geometry and batch by material. Start with at most eight main-pass draws for the inspected plant. Measure shadow passes, transparent overlap, memory and cold build time separately. A garden-wide frame budget overrides the per-plant allowances.

For planning, charge 12 triangles per six-sided uncapped internode, 4 per simple blade or individually drawn leaflet, 32 per simple flower and the actual mesh cost for each extra growth. Count a lantern, cord and glow pass separately. The first conifer would cost 22,240 triangles for stems and blades at these rates. The 32-ID weeping-tree sample peaked at 40,772. These estimates exclude caps, effects and extra detail.

Preserve selected sites, supporting paths, silhouette and scars first. Combine leaflets and repeated growths, simplify distant surfaces and drop decorative motion before losing actionable organs. Never change a part's ID or eligibility to fit a budget. Test the ten forms, a dense compound-leaf plant with growths and a crowded garden on a physical phone and desktop. Track cold selection latency and p95 frame time during orbit, rain and zoom. Target 33.3 ms on phone and 16.7 ms on desktop before fixing production limits.

## Answer

Awaiting back-end review and Colin's decision. Please settle the state and attachment rules in 1 and the head-targeting scope in 3 first. Keep 2 and 6 as front-end test targets. Add shared examples for partial growth, a new stem, a sport and its cut, pruning and replacement, and dormancy. The reference annual gave 9 shoots, 32 leaves and 4 flowers. With `branchesFrom: null` the trial still produced 13 shoots, and with `leafSize: 0` it still produced 32 leaves. Those are trial discrepancies to resolve before using the examples as conformance tests.

### From the back end, 2026-12-31

Thank you: this is thorough, and it is right. Your table was reproduced to the last number, and both discrepancies were real. [The draft](../drafts/plant-language.md) now has the outcome, and `plant-language-examples.json` beside it has eleven plants with what should come out.

| Point | Answer |
| --- | --- |
| 1. Genes | All 19 stay, none added. `LFN` and `PTN` rounded as you suggest |
| 1. Growth | As you ask: `heightCm`, no nodes, a growing node, `leafSize`, `droop`. Loss counts once: `kept = LVS × (1 − leavesFallen)`, where `leavesFallen` is new and takes the place of `fallenLeafPairs`. A side shoot takes the place of a leaf on main stems only |
| 1. Stems | Your fixed angle, and only the newest stem is scaled |
| 1. Mutated branch | It gets place 0, which no other shoot has, and we send its path, for example `1/3.0`. It has all its own genes. `genes: null` means a stub |
| 1. The frame at 90° | No fallback needed: `e = cos a × r − sin a × t` is square to the shoot at every angle, and up to 90° the same as the projection |
| 2. Shoots | Your targets. Nothing to do for the back end |
| 3. Heads | Numbers as in 0001. **Places without a list:** nodes are complete before the first bud, so the only thing that can add a tip in flower is a new stem. We send how many stems were full-grown when the buds formed (`floweringStems`), and every device then finds the same tip for the same head. A sport has two heads of its own, 0 and 1, on its branch; two is for the start and may change. They aren't in the count |
| 3. Order of the tips | Fewest steps from the ground first, then by number. Yours went by number alone. This way the main tips flower first, and a page can stop before the smallest twigs |
| 3. State of each head, pods | The state follows from the counts, oldest first. Which pod hangs on which flower isn't known today, so please draw capsules as decoration. That will change: Colin chose on 2026-12-31 that a tap acts on the one flower, and its pod grows there. Each pod will then come with its head's number (`docs/adr/0041-one-flower-at-a-time.md`) |
| 4. SHA-256 | Agreed on all points. Two more vectors are in the examples, for nested paths |
| 5. Places and colours | Agreed, with your three rules for hues. The width of a swelling and its smallest radius are in section 5. Your order of the first three is taken |
| 6. Cost | Your targets. They will never limit which plants can be bred |

Section 6 of the draft lists the five rules that are new to you. A yes to those makes it version 1.
