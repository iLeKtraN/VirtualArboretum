# The plant language, version 1

**Agreed by both teams on 2026-12-31** (ADR 0039; requests 0003 and 0004). The API sends it as `dna` for every plant in the garden (request 0005). It says what every value in a plant's DNA means and how a plant is built from it. It changes only by a request that both teams answer.

One idea covers all flora: **a plant is shoots; a shoot is a row of nodes; a node can bear leaves and further shoots; a shoot can end in a flower.** A palm is one shoot with a few very large leaves at the top, a grass is many shoots without branches, a cactus is a thick shoot without leaves.

`node contract/plant-language-trial.mjs ten-plants.html` draws the ten plants in ADR 0039 this way. (Several stems now stand as section 4 says, so Winterwake and the grass look a little different from the picture there.)

`plant-language-examples.json` holds 22 plants with everything that should come out: growing, a tree at three ages, a new stem, a mutated branch and its cut, pruning with and without pods, winter. Both teams' tests have to reproduce them to within 0.001 cm. `node contract/plant-language-examples.mjs` writes them. Large plants have only counts, tips and heads.

## 1. What the page gets

Beside today's `looks`, for each plant:

```jsonc
"dna": {
  "language": 1,
  "genes": { "BRA": 40, "BRP": 0.6, "PTN": null },   // all genes of section 2, always. null: not seen yet
  "state": { "heightCm": 52.7, "nodes": 6, "stems": 1, "branchesFrom": 2, "floweringStems": 1,
             "leafSize": 1, "leavesFallen": 0, "droop": 0 },
  "branch": { "path": "1/3.0", "size": 0.6, "genes": { } }   // null: it never had a mutated branch
}
```

- `genes` changes only when something is seen for the first time, or on a mutated branch, which has a `genes` of its own.
- `state` is how far the plant is today. All growth, care and loss is in it.
- `branch` is the mutated branch: where it stands, how far it has grown, and all genes of section 2 as they are on it. `genes` is `null` once it is cut and only a stub is left. The path never changes.
- The genes for shoots and leaves are never `null`. Those for flowers can be, until a bred plant has buds, and hidden traits until they are found.
- `looks.flowers` goes on telling how many heads there are and how far each is. `dna` says where they sit.
- Nothing else is needed: the same id, genes and state give the same plant on every device.
- A page that meets a higher `language` than it knows, or `dna: null`, draws the plant from `looks`.

## 2. Genes that show

"Default" is what a genome from before this version is read as, so it describes today's annuals. New genes are the mean of both alleles, except where the values are words: there the first in the list is dominant. `LFN` and `PTN` are sent as whole numbers: the mean is rounded to the nearest, and a half goes up. `LFN` may be even.

### Shoots

| Gene | Meaning | Range | Default |
| --- | --- | --- | --- |
| `THK` | Thickness at the base, as a share of the shoot's length | 0.005 to 0.5 | 0.02 |
| `WOD` | Woodiness: 0 is green, 1 is bark | 0 to 1 | 0 |
| `PHY` | Leaves and buds at a node: `opposite` (2), `alternate` (1), `whorl` (3) | words | opposite |
| `BRP` | Share of buds that grow into a side shoot | 0 to 1 | 0.60 |
| `BRA` | Angle between a side shoot and its parent | 5° to 95° | 40° |
| `BLR` | Length of a side shoot, as a share of its parent's | 0.2 to 0.8 | 0.40 |
| `API` | Leader strength: how much shorter side shoots are towards the top. 0 is a round head, 1 a cone | 0 to 1 | 0.50 |
| `GRV` | Bend: above 0 upwards, below 0 hanging | −2 to 2 | 0.25 |
| `LEN` | How far stems beside the first lean outwards | 0° to 60° | 20° |

### Leaves

| Gene | Meaning | Range | Default |
| --- | --- | --- | --- |
| `LFL` | Length of a full-grown leaf. 0 is no leaves | 0 to 300 cm | 6 cm |
| `LFW` | Width as a share of the length | 0.02 to 1.2 | 0.45 |
| `LFN` | Leaflets along a leaf. 1 is a simple leaf | 1 to 41, whole | 1 |
| `LOB` | How deeply it is lobed | 0 to 1 | 0 |
| `LFT` | Thickness: 0 is thin, 1 a succulent | 0 to 1 | 0 |
| `LFP` | Angle between a leaf and its shoot | 0° to 120° | 60° |
| `LVS` | Share of a shoot's nodes, from the tip, that keep their leaves | 0 to 1 | 1 |

### Flowers

| Gene | Meaning | Range | Default |
| --- | --- | --- | --- |
| `FLN` | Share of shoots that end in a flower | 0 to 1 | 0.70 |
| `FLZ` | Width of a flower | 0.2 to 40 cm | 5 cm |
| `PTN` | Petals | 3 to 40, whole | 5 |

The genes there are already (`FLC`, `FLD`, `LFC`, `GLD`, `TRI`, and hidden traits with their strengths once they are discovered) come in `genes` under their own names too.

### Hidden traits

All of these are always there, and `null` until the trait was seen on the plant. Added 2026-12-31 with the first answers that send them.

| Key | Once seen | How strong, 0 to 1 |
| --- | --- | --- |
| `LUM` glowing leaves | `true` | `LUMH` hue, `LUMI` strength; `LUMP` is `steady` or `pulsing` |
| `MIM` petals like an animal | `eye_spots`, `bee`, `moth_wing` | `MIMF` |
| `TCH` leaves that close | `true` | `TCHS` speed |
| `NFR` scent at night | `true` | `NFRI` |
| `MOOD` leaves that change colour under stress | `true` | `MOODH` hue |
| `THN` thorns | `true` | `THNL` length |
| `IRI` shimmering petals | `true` | `IRII` |
| `XSP` crystal sap | `true` | `XSPH` hue |
| `FRS` frost patterns | `true` | `FRSD` density |
| `CARN` sticky traps, `MNB` full-moon bloom, `SUN` turns after the sun | `true` | |
| `POD` | `rattling`, `popping` | |
| `FRM` | `weeping`, `corkscrew` | |

`RES`, `RBL`, `WRN` and `ANT` have nothing to draw and are left out. They say what the plant has. Whether a glow, a scent or a closed flower can be seen at this moment stays in `looks`.

## 3. Genes that don't show

The page never gets these. They are here so that both teams know what `state` comes from.

| Gene | Meaning | Range | Default |
| --- | --- | --- | --- |
| `HGT`, `MAT`, `LONG`, `PACE`, `VIG`, `DRT`, `NUT`, `SLF` | As now. `HGT` from 2 to 4,000 cm (P3) | | |
| `INT` | Distance between nodes, against 10 cm | 0.2 to 5 | 1 |
| `BAS` | Stems from the ground at full growth | 1 to 40 | 1 |
| `CLR` | Share of the main stem without side shoots, from the ground | 0 to 1 | 0.25 |
| `CYC` | Flowerings in a life | 1 to 60 | 1 |
| `LFY` | Share of each cycle with leaves only, before it flowers again | 0 to 0.9 | 0 |
| `NBD` | New buds: how many new heads follow each pruned one while it flowers. 0 is none. Added 2026-12-31 on Colin's idea, as a proposal (ADR 0040) | 0 to 1 | 1 |
| `RST` | Days below this temperature send it to its winter rest. 0 is never | 0 to 12 °C | 0 |
| `WKE` | How much warmer than `RST` it has to be for the plant to wake. Added 2026-12-31 (Colin) | 0.5 to 12 °C | 3 °C |
| `FDE` | Days of the plant's life in which all open heads fade. Added 2026-12-31 (Colin) | 5 to 1,000 | 25 |
| `EVG` | Share of its leaves that it keeps while it rests | 0 to 1 | 0 |
| `HRD` | Hardiness: 0 can freeze to death, 1 never does | 0 to 1 | 0 |
| `KIN` | Pollen group. Only plants of the same one can be crossed | words | *Horanthus* |

`GF` is gone. Winterwake would be about `WOD` 1, `BAS` 9, `CYC` 22, `LFY` 0.47, `RST` 7, `EVG` 0, `HRD` 1, `FDE` 285, `WKE` 3.

## 4. Formulas

`clip(x, a, b)` is x kept between a and b. Lengths are in cm. The last column says who works it out.

### How far it is (back end)

| Value | Formula | Who |
| --- | --- | --- |
| Full number of nodes | `N = clip(HGT / (10 × INT), 3, 64)` | Back |
| `state.nodes` | From 0 to `N` with age. Some plants have only a part of `N` at their first buds (request 0008). It stands still from the first bud of a flowering until its last seed, and after the first flowering it grows only while the plant has leaves alone. So does the height. Never goes down. Care doesn't change it: a neglected plant has as many nodes, closer together | Back |
| `state.heightCm` | As now | Back |
| `state.stems` | From 1 to `BAS` with age. 3.3 is three stems and a fourth that is 30% grown | Back |
| `state.floweringStems` | How many full-grown stems it had when the first buds of this flowering formed. Only these bear flowers until the next one. `null` while there is no head, and then no tip can flower | Back |
| `state.branchesFrom` | `max(2, ceil(CLR × N))`: the first node that can bear a side shoot. `null` until the plant has grown past that node, so that side shoots start at length 0 | Back |
| `state.leafSize` | 0 to 1: how far the leaves are out after a rest. 0 shows none | Back |
| `state.leavesFallen` | 0 to 1: the share of its leaves lost to season, age and rest. The page doesn't use `looks.fallenLeafPairs` beside it | Back |
| `state.droop` | 0 upright, 1 hanging. It only bends the finished plant. No part, leaf or flower comes or goes with it | Back |
| `branch.path` | `1/m.0`, where `m = max(1, ceil(w / 2))` and `w` is the number of whole nodes when it appears: node 3 of 6, and 3 of 5. No other shoot has a place 0. The path stays after a cut | Back |
| Ageing | The last `0.15 − 0.09 × WOD` of `LONG` | Back |
| One cycle | The rest of `LONG`, divided by `CYC` rounded to a whole number. After the share `LFY` for leaves, 12 parts flowering to 5 parts seeding | Back |
| Food used in a day of growth | `0.1755 × (1 − 0.655 × WOD) × (0.5 + NUT)` | Back |
| Drying, and how fast stress rises | Today's annual rates × `(1 − 0.58 × WOD)` and × `(1 − 0.5 × WOD)` | Back |

With the defaults, the last four are what the annuals have now. The factors beside `WOD` give Winterwake's present numbers.

### Chance (both)

Everything that looks random is a number from 0 to 1 that belongs to one part and one purpose:

```text
text = ["GL-1", plant id, part, purpose]            as JSON without spaces, in UTF-8
U    = first four bytes of SHA-256(text) as a whole number, highest byte first, divided by 2^32
xi   = 2U − 1
```

A part's name is its way from the ground: stem `1`; the side shoot at node 3 of stem 1, first place: `1/3.1`; one on that, at node 2: `1/3.1/2.1`. Stems, nodes and places count from 1. Place 0 is the mutated branch. A part never changes its name. The plant id is in small letters, with hyphens. `U` isn't rounded, and "is it below" means below, not equal.

| Plant id | Part | Purpose | First four bytes | U |
| --- | --- | --- | --- | --- |
| `00000000-0000-4000-8000-000000000001` | `1/3.1` | `branch` | 2570461255 | 0.598482 |
| the same | `1/3.1` | `angle` | 164949527 | 0.038405 |
| the same | `1/3.1` | `length` | 152961450 | 0.035614 |
| the same | `1` | `flower` | 1122330842 | 0.261313 |

### Shape (front end)

For a shoot of length `L`, thickness at the base `D` and `n` nodes (a fraction is a node still growing), at node `j`, with `u = min(1, j / n)`. All of this is the plant at rest, before droop and wind.

**Directions.** A shoot has a direction `t` and beside it `e`, at right angles; `f = t × e`. `y` is up.

| Value | Formula |
| --- | --- |
| First stem | `L = heightCm`, `D = THK × L`, `n = state.nodes`, upright, `e = (1, 0, 0)` |
| Further stems, `b` from 2 | `L = heightCm × (0.9 + 0.12 xi_length) × g` and `n = state.nodes × g`, where `g = min(1, stems − b + 1)` is how far it has grown. It stands `heightCm × THK` from the first, in the direction `137.507764° (b − 2) + 20° xi_bearing`, and leans that way by `clip(LEN × (1 + 0.4 xi_lean), 0°, 85°)`. `e` is `(1, 0, 0)` made square to `t` |
| Without nodes (`n = 0`) | One straight piece of length `L`: no leaves, side shoots or flower |
| Nodes | `L / n` apart. The last one, if still growing, is `n − j + 1` of that |
| Thickness at `u` | `D × max(0.1, (1 − 2u / 3) × (1 + SWL × exp(−((u − SWP) / 0.2)²)))` |
| Is there a side shoot? | `U_branch < BRP`, below the last node, at most three steps from the ground. On a main stem only from `branchesFrom` on, and none while that is `null` |
| Its length | `L × BLR × (1 − API × u) × clip((n − j) / 3, 0, 1) × (1 + 0.1 xi_length)`. Below 3% of `heightCm` there is no shoot yet |
| Its thickness | Half the parent's at that node |
| Its nodes | `clip(n × its length / L, 1, 24)` |
| Its direction | `r = cos φ × e + sin φ × f`. With `a = clip(BRA + 3 xi_angle, 5°, 95°)`, its `t` is `cos a × t + sin a × r` and its `e` is `cos a × r − sin a × t`. These are at right angles for every `a`, so 90° is no special case |
| `φ`, for place `p` | Turn `90°` (opposite), `137.507764°` (alternate) or `60°` (whorl) times `(j − 1)`, plus `(p − 1) × 360° / places`. Place 0: plus `180° / places`, halfway between two others |
| Mutated branch | At `branch.path`, always, also at the last node. Length `L × BLR × max(0.25, 1 − API × u) × branch.size` with its own genes, so it never has length 0 once it is there; angle, nodes and thickness as any side shoot's. Everything on it follows `branch.genes` |
| Bend from one node to the next | `12° × GRV` times how far the shoot is from upright, plus `6° xi_turn` towards `e`, together at most 20°. `e` is then made square to `t` again |
| Leaves at a node | One at each place, if `j > n × (1 − kept)`, with `kept = LVS × (1 − leavesFallen)`; none if `kept` is 0. So what falls counts once. On a main stem a side shoot takes the place of the leaf there; on a side shoot both stay |
| Size of a leaf | `LFL × clip((n − j + 1) / 3, 0.35, 1) × min(1, n − j + 1) × leafSize`, angle `clip(LFP + 5 xi_leaf, 0°, 120°)` |
| Tips that can flower | `U_flower < FLN`, on the first `floweringStems` stems, but not on the mutated branch. None while `floweringStems` is `null` |

### Which tip bears which head (both)

**Which heads are there.** Heads are numbered from 0 in each flowering. A cut takes the oldest ones that bear no pod. So the numbers that are gone are the `pruned` lowest ones without a pod from this flowering, and the others are there in order. If 0 and 2 bear pods and a cut takes two, then 0, 2 and 4 are there, and the next new one is 5. Without pods the oldest one is `pruned`, as in request 0001. The mutated branch's pods and pods from earlier flowerings don't count here. A head that gets a pod later was not cut, so this holds for every moment of a replay with the pods and cuts there were by then.

`looks.flowers` tells how many there are and how far they are, counted over those still there, from the oldest.

**Where they sit.**

1. Put the tips that can flower in order: those with the fewest steps from the ground first (`1`, then `1/4.2`, then `1/2.2/1.2`), and then by the numbers in the path, so that node 2 comes before node 10. If the plant has heads but no tip can flower (as with `FLN` 0), all sit on tip `1`.
2. With `T` tips, head `h` sits on tip `h mod T` (counted from 0), as its stalk number `floor(h / T) + 1`.

The tips stay the same for a whole flowering, because no node is added in one, and a stem that grows later waits for the next one. So a head keeps its place, and every device finds it without any list. A cut head leaves a stub at its place, and the new one gets the next number.

Whether a tip can flower doesn't depend on how much detail is drawn. A page that leaves out small twigs far away still gives each head the same tip.

**The mutated branch** bears two flowers of its own, at the plant's pace, which aren't in the count. They are its heads 0 and 1, and both sit on the branch's own tip, as stalks 1 and 2. They don't use its side twigs, because the branch may still grow in flower and a flower would move. Cutting spent flowers leaves them. Two is for the start: Colin wants to look at the number again later (G29), so don't build on it being fixed.

**Pods** each come with their flowering, branch or not, and head number (`flowering` and `flower`, request 0006).

### Checked

For the first plant of the trial (all defaults, 60 cm, 6 nodes, side shoots from node 2) this gives 9 shoots, 32 leaves and 4 tips that can flower. The side shoot `1/3.1` exists, because 0.598 is below 0.60. With `branchesFrom: null` there is 1 shoot, and with `leafSize: 0` there are no leaves.

Growing nine plants of three kinds from no node to all in 300 steps, no shoot ever vanished or got shorter against the plant's height, and none appeared longer than 3.4% of it. New stems moved no older one and no flower.

A second program in another language, written from this text alone, gave the first 19 examples to within 0.000001 cm.

How leaves, bark and petals look in detail, movement, light and simpler versions for far away are the front end's own and need no agreement.

## 5. Room for fantasy features (P6 to P8)

A **growth** is what a shoot bears besides leaves and flowers, such as a cap, a lantern or a thorn (Colin chose the word, 2026-12-30). This is part of version 1, so that later features are new values and not a new structure.

| Gene | Meaning | Values | Default |
| --- | --- | --- | --- |
| `LCH`, `LCT` | Leaf colour at the base and at the tip, as a hue | 0° to 360° | 99, today's green, both |
| `BKC` | Bark colour, as a hue | 0° to 360° | 27, today's brown |
| `SWL`, `SWP` | How much a shoot swells, and where along it | −1 to 2, 0 to 1 | 0, 0 |
| `ORT` | What a tip bears | `flower`, `none` | flower |
| `ORN`, `ORB`, `ORU`, `ORF` | What a node, the bark, the underside of a branch and the foot bear | `none` | none |

Hues are degrees, where 360 is 0 again. From one to the other they go the shorter way round, and upwards when both are 180° apart. The same hue twice is a leaf of one colour. How strong and how light a colour is, the page chooses. The bark is the surface of any shoot, green ones too. The underside is where it points down at rest, so a growth stays put in the wind.

With `SWL` 0 a shoot tapers evenly. `SWL` 1 makes it twice as thick at `SWP`, over about a fifth of its length to each side; −1 makes a waist, but never thinner than a tenth of the base. A place can bear one kind of growth in version 1. A growth's number, size and colour come with the first growth that needs them.

| Feature | How it would come in |
| --- | --- |
| Gradients | `LCH` to `LCT`; petals likewise |
| Iridescence | The hidden trait `IRI` is there already, and sent (request 0002) |
| Glow | `LUM` is there already: hue, strength and pulse. Where it glows (veins, edges, spots, tips) would be a new gene |
| Translucent leaves; twisted, rolled or wavy ones | One gene each |
| Bark skins; twisted trunks | A list of words; a number of strands |
| Swollen, bottle and club-shaped trunks | `SWL`, `SWP` |
| Caps, pods, lanterns, orbs, tendrils, hanging strings, bristles, thorns | New words for the five places |
| A blossom on a trunk | `flower` as a word for the bark |

Most would sleep in a genome and be found, as hidden traits are now, and arrive in `genes` only then. They are looks: a growth does nothing for the plant's life unless a rule says so.

## 6. How it goes on

The first features beyond today's looks, in the front end's order: two leaf colours (`LCH`, `LCT`), swollen stems (`SWL`, `SWP`), hanging lanterns (a word for `ORU`, later and with a request of its own).

How many shoots and triangles a page draws is the front end's own. A plant that is drawn with less detail keeps its parts, names and flowers.

`ORT` is `flower` for every plant in version 1. A plant with `none` would have no heads, no pollen and no seeds: `floweringStems` would be `null` and all counts 0. What that means for its life has to be decided before any plant gets it.

A tap acts on one flower (Colin, 2026-12-31): it gets the pollen, and its pod grows there (`docs/adr/0041-one-flower-at-a-time.md`).
