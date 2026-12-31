# The plant language, version 1 (draft)

**Accepted by Colin 2026-12-30 with ADR 0039. The front-end team hasn't answered yet (section 6): build nothing on it until then.** It says what every value in a plant's DNA means and how a plant is built from it. When it is agreed it moves up to `contract/`, and changes only by a request that both teams answer.

One idea covers all flora: **a plant is shoots; a shoot is a row of nodes; a node can bear leaves and further shoots; a shoot can end in a flower.** A palm is one shoot with a few very large leaves at the top, a grass is many shoots without branches, a cactus is a thick shoot without leaves.

`node contract/drafts/plant-language-trial.mjs ten-plants.html` draws the ten plants in ADR 0039 this way.

## 1. What the page would get

Beside today's `looks`, for each plant:

```jsonc
"dna": {
  "language": 1,
  "genes": { "BRA": 40, "BRP": 0.6, "PTN": null },   // all genes of section 2, always. null: not seen yet
  "state": { "heightCm": 52.7, "nodes": 6.4, "stems": 1, "branchesFrom": 2, "leafSize": 1, "droop": 0 }
}
```

- `genes` changes only when something is seen for the first time, or on a mutated branch, which has a `genes` of its own.
- `state` is how far the plant is today. All growth, care and loss is in it.
- Nothing else is needed: the same id, genes and state give the same plant on every device.
- A page that meets a higher `language` than it knows draws the plant from `looks`.

## 2. Genes that show

"Default" is what a genome from before this version is read as, so it describes today's annuals. New genes are the mean of both alleles, except where the values are words: there the first in the list is dominant.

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
| `LFN` | Leaflets along a leaf. 1 is a simple leaf | 1 to 41 | 1 |
| `LOB` | How deeply it is lobed | 0 to 1 | 0 |
| `LFT` | Thickness: 0 is thin, 1 a succulent | 0 to 1 | 0 |
| `LFP` | Angle between a leaf and its shoot | 0° to 120° | 60° |
| `LVS` | Share of a shoot's nodes, from the tip, that keep their leaves | 0 to 1 | 1 |

### Flowers

| Gene | Meaning | Range | Default |
| --- | --- | --- | --- |
| `FLN` | Share of shoots that end in a flower | 0 to 1 | 0.70 |
| `FLZ` | Width of a flower | 0.2 to 40 cm | 5 cm |
| `PTN` | Petals | 3 to 40 | 5 |

The genes there are already (`FLC`, `FLD`, `LFC`, `GLD`, `TRI`, and hidden traits with their strengths once they are discovered) come in `genes` under their own names too.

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
| `EVG` | Share of its leaves that it keeps while it rests | 0 to 1 | 0 |
| `HRD` | Hardiness: 0 can freeze to death, 1 never does | 0 to 1 | 0 |
| `KIN` | Pollen group. Only plants of the same one can be crossed | words | *Horanthus* |

`GF` is gone. Winterwake would be about `WOD` 1, `BAS` 9, `CYC` 22, `LFY` 0.47, `RST` 7, `EVG` 0, `HRD` 1.

## 4. Formulas

`clip(x, a, b)` is x kept between a and b. Lengths are in cm. The last column says who works it out.

### How far it is (back end)

| Value | Formula | Who |
| --- | --- | --- |
| Full number of nodes | `N = clip(HGT / (10 × INT), 3, 64)` | Back |
| `state.nodes` | From 0 to `N` with age, as leaf pairs do now. Never goes down | Back |
| `state.heightCm` | As now | Back |
| `state.stems` | From 1 to `BAS` with age | Back |
| `state.branchesFrom` | `max(2, ceil(CLR × N))`: the first node that can bear a side shoot. `null` until the plant has side shoots | Back |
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

A part's name is its way from the ground: stem `1`; the side shoot at node 3 of stem 1, first place: `1/3.1`; one on that, at node 2: `1/3.1/2.1`. Stems, nodes and places count from 1. A part never changes its name.

| Plant id | Part | Purpose | First four bytes | U |
| --- | --- | --- | --- | --- |
| `00000000-0000-4000-8000-000000000001` | `1/3.1` | `branch` | 2570461255 | 0.598482 |
| the same | `1/3.1` | `angle` | 164949527 | 0.038405 |
| the same | `1/3.1` | `length` | 152961450 | 0.035614 |
| the same | `1` | `flower` | 1122330842 | 0.261313 |

### Shape (front end)

For a shoot of length `L`, thickness at the base `D` and `n` nodes (a fraction is a node still growing), at node `j`, with `u = j / n`:

| Value | Formula |
| --- | --- |
| First stem | `L = heightCm`, `D = THK × L`, `n = state.nodes`, upright |
| Further stems | `L = heightCm × (0.9 + 0.12 xi_length)`, leaning by `LEN × (1 + 0.4 xi_lean)`, spread evenly around the first |
| Thickness at `u` | `D × (1 − 2u / 3)` |
| Is there a side shoot? | `U_branch < BRP`, below the last node, on a main stem from `branchesFrom` on, and at most three steps from the ground |
| Its length | `L × BLR × (1 − API × u) × clip((n − j) / 3, 0, 1) × (1 + 0.1 xi_length)`. Not drawn below 3% of the plant's height |
| Its thickness | Half the parent's at that node |
| Its nodes | `clip(n × its length / L, 1, 24)` |
| Its angle | `clip(BRA + 3 xi_angle, 5°, 95°)` |
| Direction around the stem, place `k` from 0 | opposite: `90° (j − 1) + 180° k` · alternate: `137.507764° (j − 1)` · whorl: `60° (j − 1) + 120° k` |
| Bend from one node to the next | `12° × GRV` times how far the shoot is from upright, plus `6° xi_turn` to the side, together at most 20° |
| Leaf at a node | From `n × (1 − LVS)` up. Length `LFL × clip((n − j + 1) / 3, 0.35, 1) × leafSize`, angle `LFP + 5 xi_leaf` |
| Flower at the tip | `U_flower < FLN`, once the plant is in flower |

For the first plant of the trial (all defaults, 60 cm, 6 nodes, side shoots from node 2) this gives 9 shoots, 32 leaves and 4 flowers. The side shoot `1/3.1` exists, because 0.598 is below 0.60.

How leaves, bark and petals look in detail, movement, light and simpler versions for far away are the front end's own and need no agreement.

## 5. Room for fantasy features (P6 to P8)

A **growth** is what a shoot bears besides leaves and flowers, such as a cap, a lantern or a thorn (Colin chose the word, 2026-12-30). This is part of version 1, so that later features are new values and not a new structure.

| Gene | Meaning | Values | Default |
| --- | --- | --- | --- |
| `LCH`, `LCT` | Leaf colour at the base and at the tip, as a hue | 0° to 360° | today's green, both |
| `BKC` | Bark colour, as a hue | 0° to 360° | today's brown |
| `SWL`, `SWP` | How much a shoot swells, and where along it | −1 to 2, 0 to 1 | 0, 0 |
| `ORT` | What a tip bears | `flower`, `none` | flower |
| `ORN`, `ORB`, `ORU`, `ORF` | What a node, the bark, the underside of a branch and the foot bear | `none` | none |

With `SWL` 0 a shoot tapers as in section 4. A growth's number, size and colour come with the first growth that needs them.

| Feature | How it would come in |
| --- | --- |
| Gradients | `LCH` to `LCT`; petals likewise |
| Iridescence | The hidden trait `IRI` is there already, but isn't sent yet (G24) |
| Glow | `LUM` is there already: hue, strength and pulse. Where it glows (veins, edges, spots, tips) would be a new gene |
| Translucent leaves; twisted, rolled or wavy ones | One gene each |
| Bark skins; twisted trunks | A list of words; a number of strands |
| Swollen, bottle and club-shaped trunks | `SWL`, `SWP` |
| Caps, pods, lanterns, orbs, tendrils, hanging strings, bristles, thorns | New words for the five places |
| A blossom on a trunk | `flower` as a word for the bark |

Most would sleep in a genome and be found, as hidden traits are now, and arrive in `genes` only then. They are looks: a growth does nothing for the plant's life unless a rule says so.

## 6. Open points for both teams

1. Is the list in section 2 enough for the looks that the front end has in mind? What is missing, and what is never used?
2. How many shoots can the page draw? The broad tree has 319 and the conifer 375, with up to 2,755 leaves.
3. Buds, spent heads and pods are numbered in today's `looks.flowers`. Which shoot bears which has to be settled before a flower can be tapped in the drawing.
4. SHA-256 in a browser is asynchronous. A small synchronous version of our own is about 40 lines; is that acceptable?
5. Are the five places and the two colours in section 5 right for the fantasy features you have in mind? Which three would you want first?
6. What is the most that one plant may cost to draw? With growths, a limit by number of shoots alone isn't enough.
