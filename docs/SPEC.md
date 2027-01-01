# Specification: Phase 1, One Plant

Version 1.1.18 · Status: **Approved** 2026-12-25 · Owner: Colin

This is the first deliverable of the project: a specification, not code. It covers a single plant living a full life cycle, driven by a genome and gardener care, in a fixed test environment behind the environment port. The environment sits behind a port so that the shared world can grow around the plant later without changing it. No section is approved until marked `Status: Approved`. Each section is approved before any code is written for it.

Sections marked **TBD** are placeholders. Items marked **(Assumption)** are proposals to confirm.

## 1. Scope

### In scope
- One living plant at a time, one gardener, one fixed test environment. A new seed can be planted once the plant has died; past plants stay viewable (Colin, 2026-12-24, G15). From Phase 3 a gardener has twelve places (`spec/phase-3.md`).
- Full life cycle from seed to death (or to seeding).
- A genome present from the first plant, including fantasy traits.
- Gardener care actions and the consequences of neglect.
- A way to see the plant (rendering) and act on it.
- Notices to the gardener about their plant, in the app and by device (web) push; email once a sending service is chosen (ADR 0016, G10).

### Out of scope (later phases)
- Growth replay, field journal and guesses (Phase 1b), herbarium, family tree and named varieties (Phase 3), giving seeds and seasonal sightings (Phase 4): agreed by Colin 2026-12-25, `spec/engagement.md`. The details of Phase 1b are approved (`spec/phase-1b.md`), the others wait.
- Real-world clock and location (Phase 2).
- Multiple plants, pollination, hybrids (Phase 3).
- Shared regions, other gardeners, pollinators (Phase 4).
- Portals, weather, wind, travellers (Phase 5).
- Seasonal seed and sapling availability (Phase 2) and wild flora hotspots (Phase 4): accepted 2026-12-22, `adr/0018-seed-seasons-and-wild-hotspots.md`; specified in those phases.

The world-layer questions (H3 resolution, travel, location verification, seed climate fit, weather tick) are listed in `KNOWN-GAPS.md` and wait for their phases.

## 2. Opening questions (must be answered first)

The handoff states these two shape the plant core and belong in the spec's opening pages.

### 2.1 Compression factor
- **Question:** what is the compression factor, and is it one value or set per species or life stage?
- **Answer (accepted 2026-12-09, `adr/0002-compression-factor.md`):** one global factor in configuration plus an inheritable pace gene, so shrubs and trees can run faster than annuals; stage durations in biological time in the genome. This replaces the earlier assumption of a per-stage multiplier in the genome. Global factor starts at ~9, to tune in play. Real-time targets per growth form (starting values): annual completes its life in ~4 weeks; shrub first flowers in 2 to 3 months; tree first flowers in 6 to 12 months, then lives on for years. Pace per growth form is set from these targets.

### 2.2 Ageing while the gardener is away
- **Question:** is ageing worked out from timestamps on each visit (lazy evaluation), or advanced by a background tick?
- **Answer (accepted 2026-12-09, `adr/0001-ageing-model.md`):** lazy catch-up from a checkpoint, stepping through the gap on a fixed world-time grid and asking the environment port whether growth was permitted at each step. Catch-up must be path independent: visiting more often never changes a plant's life, only care does. For notices, each advance also predicts the plant's next notable event (`next_event_at`), and a small in-process job advances only plants whose event is due.
- **Engine (accepted 2026-12-19, `adr/0017-catch-up-engine.md`):** one-hour steps on UTC hour boundaries. Care applies from the start of the step it falls in. A plant's life starts at the next hour after planting (`planted_at` rounded up). Reads save to the last boundary, then project the rest to now without saving. Random draws come from a counter-based hash keyed by plant seed, step and purpose; whether and when a sport appears is drawn once at planting. The next event is predicted by simulating forward with no care, up to 14 days. Every write path locks the plant row first and stamps world time inside the lock. Care rates, stage shares and milestones live in a versioned rules file (`rules/core-rules.vNNNN.json`); a plant keeps the stage shares and milestones of the rules version it was planted with, while other rule and factor changes apply from its next catch-up. The order of work inside a step is fixed by the ADR.

## 3. Domain model

Status: **Approved** 2026-12-24 (Colin).

### 3.1 Plant
Identity (internal id plus a public id), owning gardener, germline genome, random seed, planted time, stage, alive flag, accumulated biological age, checkpoint time (`state_as_of`), a versioned core-owned state document (health, hydration, nutrients and so on, shape set by §4; format version 1 in §8, ADR 0015), predicted next event, and any somatic sports. Care history and notable events are append-only logs. Stored shape: ADR 0005.

### 3.2 Genome
Settled shape (from the handoff): genetic principles applied loosely, with room for fantasy traits. Simple dominant/recessive inheritance for discrete features, blended inheritance for continuous ones, a small mutation rate, and fantasy traits inherited by the same rules. 

**Encoding (accepted 2026-12-09, `adr/0003-genome-sequence-encoding.md`):** the genome is two readable locus strings, one from each parent, with a format version. Gene meaning comes from a data-defined gene catalogue. A compact checksummed code is generated from the strings for sharing. Designers edit genomes; gardeners can share and view codes. Planting from a code is a Phase 2 question. Dormancy uses recessive alleles, silent alleles and preserved unknown loci.

**Novel traits (accepted 2026-12-09, `adr/0004-novel-traits.md`):** rare, unusual mutations must be able to surface, such as bioluminescence, mimicry of insect, bird or animal features, and repurposed genes (as in the Venus flytrap, sundew and waterwheel). Mechanism: latent loci switched on by a rare activation mutation, inherited normally once active; compound traits expressed only when a set of alleles is present together; novel traits carry mutable, blendable parameters; rare somatic sports let a single plant show a novel trait. Activation rarity is a tuning value per trait.

**First gene catalogue (accepted 2026-12-10, `adr/0007-first-genome-gene-catalogue.md`):** 12 ordinary loci, two latent novel traits with parameter loci, one compound trait. Discrete loci use complete dominance (ordered allele series); continuous loci express the mean of the two alleles, clamped to range. Somatic sports change appearance and novel-trait loci only, so a plant keeps one biological clock. Full catalogue, founder genome and entry fields in the ADR.

| Code | Gene | Kind | Alleles / range | Fantasy? |
| --- | --- | --- | --- | --- |
| `PACE` | Pace | Continuous | 0.25 to 32 (annual 1.00) | Loose genetics |
| `GF` | Growth form. **Gone from catalogue version 3**, which has a gene for each property instead (ADR 0039; `contract/plant-language.md`) | Discrete | `a` annual > `s` shrub > `t` tree | No |
| `MAT` | Maturity (sowing to first flower) | Continuous | 50 to 120 biological days | No |
| `LONG` | Longevity (first flower to death) | Continuous | 20 to 80 biological days | No |
| `HGT` | Height potential | Continuous | 20 to 150 cm | No |
| `VIG` | Vigour | Continuous | 0 to 1 | No |
| `DRT` | Drought tolerance | Continuous | 0 to 1 | No |
| `NUT` | Nutrient demand | Continuous | 0 to 1 | No |
| `FLC` | Flower colour | Discrete | `R` > `Y` > `W` | No |
| `FLD` | Petal form | Discrete | `S` single > `d` double | No |
| `LFC` | Leaf form | Discrete | `F` flat > `c` cupped | No |
| `GLD` | Leaf glands | Discrete | `G` plain > `g` glandular | No |
| `TRI` | Leaf hairs | Continuous | 0 to 1 | No |
| `LUM` | Bioluminescence (latent) | Discrete | `0` silent, `L` glowing | Yes |
| `LUMH`, `LUMI`, `LUMP` | Glow hue, intensity, rhythm | Parameters | 0 to 1, 0 to 1, `s` > `p` | Yes |
| `MIM` | Mimicry (latent) | Discrete | `0` silent, `E` eye-spots > `B` bee lip > `M` moth wing | Yes |
| `MIMF` | Mimicry fidelity | Parameter | 0 to 1 | Yes |
| `CARN` | Sticky-trap leaves (compound, no locus) | Rule | `cc` + `gg` + `TRI` ≥ 0.70 | Yes |

- Tuning values (starting, configuration): germline mutation 1 in 200 per locus per seed; continuous nudge 5% of range (pace on a log scale); somatic sport 1 in 20 plant lives; 1 in 50 sports activates a latent trait (about 1 in 1,000 plants).
- Fantasy traits follow the same inheritance rules.
- **Founder genome (accepted 2026-12-10, `adr/0014-founder-genome.md`):** `annual-01` against catalogue version 1, file `founders/annual-01.json`, loaded by the migration runner into `genome` and the `founder` table (migration 0006). Canonical text: header `VA1 C<catalogue version>`, then strand 1 and strand 2, loci in catalogue `sort_order`, continuous values with the locus's decimals, LF line endings; hash is SHA-256 of that text. Shows red single flowers and cupped hairy leaves; hides yellow and double flowers, glandular leaves (one sport from sticky traps) and one piece each of sun tracking, rattling pods, weeping form and rebloom.
- **More hidden traits (accepted 2026-12-10, `adr/0009-more-hidden-traits.md`, amends ADR 0007):** every locus is carried from the first founder; each trait's effect is built in the phase that can support it. Rarity by mechanism: M1 single activation (can surface in Phase 1 on a sport), M2 two-step activation through a silent primed allele (generations in), M3 two recessive pieces (through breeding). One shared rarity budget: 1 in 50 sports activates any latent trait, split by weight. Triggers control expression only, never activation.

| Trait | Loci | Mechanism | Trigger | Effect built in |
| --- | --- | --- | --- | --- |
| Touch-closing leaves | `TCH`, `TCHS` | M1 | Gardener taps a leaf (read-only) | Phase 1 |
| Night fragrance | `NFR`, `NFRI` | M1 | Night | Phase 1 |
| Condition-coloured leaves | `MOOD`, `MOODH` | M1 | Stress band | Phase 1 |
| Stress thorns | `THN`, `THNL` | M1 | Stressed or worse | Phase 1 |
| Iridescent petals | `IRI`, `IRII` | M2 | Flowering | Phase 1 |
| Crystal sap | `XSP`, `XSPH` | M2 | When pruned | Phase 1 |
| Full-moon bloom | `MNB` | M2 | Near full moon | Phase 1 |
| Resurrection | `RES` | M2 | Drought: dormant instead of dead | Phase 1 |
| Frost-patterned leaves | `FRS`, `FRSD` | M2 | Frost | Phase 2 |
| Warns neighbours | `WRN` | M2 | Nearby plant stressed | Phase 3 |
| Ant guards | `ANT` | M2 | None | Phase 4 |
| Follows the sun | `SUN1`, `SUN2` | M3 | Daytime | Phase 1 |
| Rattling or popping pods | `PODA`, `PODD` | M3 | Seeding | Phase 1 |
| Weeping or corkscrew form | `FRM`, `STF` | M3 | None | Phase 1 |
| Rebloom | `RBL1`, `RBL2` | M3 | After first flowering, if well kept | Phase 1 |

- Founder: M1 and M2 loci silent on both strings with varied parameters; for each M3 trait the founder carries one recessive piece at one locus only.
- **Sports and discovery (accepted 2026-12-24, `adr/0021-sports-and-trait-discovery.md`):** 1 in 20 lives has one sport, settled by the plant's seed, and it always shows. 48 in 50 change the branch's looks, 1 in 50 completes a hidden trait the plant is one change away from, and 1 in 50 switches on a dormant single-activation trait. A change to flowers waits for the first flower. Only sticky traps on a branch affect the plant's life. The gardener can cut the branch for good, at the price of a healthy cut. A trait counts as discovered the first time it shows (table in the ADR); touch-closing leaves are discovered by the first tap that closes them, recorded as the care action `touch`. Predictions never reveal a coming sport or discovery.
- Stage durations (§3.3) are shares of `MAT` and `LONG`, set in the rules file (ADR 0017). From rules version 4 the same shares hold for every plant, and genes say how woody it is, how often it flowers and whether it rests (ADR 0039). `MAT` and `LONG` ranges widen when the first shrub or tree founder is authored (catalogue change, no migration).

- **Natural differences (accepted 2026-12-24, `adr/0025-natural-differences.md`):** each plant's height, time to first flower and time from first flower to death differ from its genes' values by its own fixed factors, typically up to 5%, drawn from its random seed. They are not inherited; genes are.

### 3.3 Life cycle stages
**Accepted 2026-12-10 (`adr/0010-life-cycle-stages.md`).** Six stages for every growth form: `seed`, `seedling`, `vegetative`, `flowering`, `seeding`, `senescent`. Separate axes, not stages: alive (`plant.is_alive`), condition (§4.1 bands) and dormancy (`state.dormancy`, reason `drought` in Phase 1, `winter` from Phase 2). Germination is the `seed` to `seedling` transition. Death sets `is_alive = 0`; the stage freezes where the plant died; the `died` event records the cause (`neglect`, `old_age`).

Transitions happen when biological age crosses a boundary set by shares of `MAT` and `LONG` (until rules version 3 by growth form, from version 4 by the genes `WOD`, `CYC` and `LFY`, ADR 0039), plus offsets from deadheading and rebloom. Wilting, dying and dormancy pause development, so stage is a pure function of biological age. Annuals make one pass; shrubs and trees return to `vegetative` after seeding and cycle until `LONG` is used up (Phase 1: cycle length from the catalogue; from Phase 2: flowering season from the port). Phase 1 builds the annual path.

| Stage | Entry condition | Share (annual, starting) | Exit condition |
| --- | --- | --- | --- |
| `seed` | Planted | 3% of `MAT` | Germinates |
| `seedling` | Germinated | 12% of `MAT` | Biological age passes 15% of `MAT` |
| `vegetative` | From seedling, or (perennials) after seeding | 85% of `MAT`; perennials: rest share of the cycle | Biological age reaches `MAT` (first flower), or next cycle starts |
| `flowering` | First flower or next cycle | 60% of `LONG`; deadheading delays seeding (cap +30%, life extends by the same) | Seeding starts; rebloom adds one flush first if expressed and well kept |
| `seeding` | Flowering ends | 25% of `LONG` | Annual: senescence. Perennial: back to `vegetative` unless `LONG` is used up |
| `senescent` | Seeding ends (annual) or `LONG` used up (perennial) | 15% of `LONG` | Death from old age |

Founder annual: about 27 real days from planting to death (seed ~0.5 day, seedling ~2, vegetative ~14.5, flowering ~6, seeding ~2, senescent ~1.5). Stage codes are rows in `dbo.life_stage`, enforced by a foreign key (ADR 0011, migration 0003).

### 3.4 Clocks
- **Two clocks (settled):** a real-time world clock (seasons, day/night) gates a compressed biological clock (rate of maturation).
- **World clock:** in Phase 1, supplied by the fixed test environment. From Phase 2, real-world seasons and day/night follow the gardener's approximate location.
- **Biological clock:** advances at the compressed rate only while the world clock permits growth.
- The world clock gates the biological clock; it never sets its rate.

## 4. Gardener care

Status: **Approved** 2026-12-24 (Colin)

Gardener interaction is part of the starting slice: the gardener comes back regularly to tend the plant, like a virtual pet, and the plant grows and flowers, or wilts and dies, depending on that care.

**Accepted 2026-12-10 (`adr/0008-care-and-neglect.md`).** Three actions: water, feed, prune. Shelter is deferred to the Phase 2 spec (seasons), since the fixed environment has nothing to shelter from. Needs are meters in the core-owned state: hydration drains on world time (base rate from the environment port's evaporation value, slowed by `DRT` and `TRI`); nutrients are used by biological growth (`NUT`). No cooldowns: over-care has natural penalties.

| Action | Effect | Over-use effect | Cooldown |
| --- | --- | --- | --- |
| Water | Hydration to full (1.0) | Above full: waterlogged, adds stress until it drains | None |
| Feed | Nutrients up by about 0.6 | Above full: root burn, adds stress | None |
| Prune | Removes spent flowers (extends flowering) or wilted growth (faster recovery); a sport branch only if the gardener chooses it | Cutting healthy growth: small stress, smaller realised size | None |

Care shapes the outcome beyond survival: a running average of condition decides how much of the plant's `HGT` potential and flowering it reaches. Care never changes how often hidden traits arise.

### 4.1 Neglect, wilting and death

One `stress` value (0 to 1) rises while any need is unmet and falls while all are met (faster with higher `VIG`), with hysteresis between bands.

| Condition | Stress | What happens | Recoverable? |
| --- | --- | --- | --- |
| Healthy | below 0.25 | Normal growth | n/a |
| Stressed | 0.25 to 0.5 | Slight droop; growth continues | Yes |
| Wilting | 0.5 to 0.8 | Development pauses; notice | Yes, with damaged growth to prune |
| Dying | 0.8 to 1 | Browning; urgent notice | Yes, with lasting loss of size |
| Dead | 1 | `died` event | No, final |

Starting targets for the founder with no care: stress starts at ~2.5 real days, wilting at ~4 days, death at ~7 days. Water every 2 to 3 days and feed about weekly. No holiday mode in Phase 1. Exception (ADR 0009): a resurrection plant (`RES`) goes dormant instead of dying when dryness alone would kill it, and revives when watered.

### 4.2 Rates

**Accepted 2026-12-24 (`adr/0020-care-and-stress-rates.md`).** Values live in `rules/core-rules.v0001.json`; the ADR holds every formula. Rates are per real day unless marked, and a retune is a new rules file version.

- **Drying:** 0.36 × evaporation × (1 − 0.35 × `DRT` − 0.15 × `TRI`). Dry below 0.35, which the founder reaches at 2.5 days.
- **Hunger:** 0.0195 × (0.5 + `NUT`) per biological day. Hungry below 0.20.
- **Water:** fills to 1.0. Only water given above a moist line of 0.75 overflows, up to 1.5.
- **Feed:** adds 0.6, up to 1.6. Anything above 1.0 also washes out at 0.25 a day.
- **Stress rises** by 1/3 while dry, 0.10 while hungry, 0.15 while waterlogged or root-burned. The largest applies, plus half of each other one. From stress 0.5 up, the rise is halved. `VIG` slows it.
- **Stress falls** by 0.35 while all needs are met, faster with `VIG`, slower with untrimmed damage. A band is left 0.05 below the line it was entered at.
- **Size and flowers** reach half their potential at a life average of 0.50 and all of it at 0.95, less any lasting size loss.
- **Events:** `needs_water` and `needs_food` happen when the dry or hungry line is crossed. A healthy cut can't lift stress above 0.75.

## 5. Environment port contract

Status: **Approved** 2026-12-24 (Colin)

**Accepted 2026-12-22 (`adr/0019-environment-port-contract.md`).** The port is the only way the plant core sees the world. It is read-only, and has one method: conditions at a UTC instant. The host hands the core an environment already set up for the plant's place, so the core never holds a location. Interface: `ARCHITECTURE.md`.

| Value | Range | Meaning | Fixed environment (Phase 1) |
| --- | --- | --- | --- |
| `GrowthPermitted` | true/false | The world clock's gate on the biological clock | Same as daylight |
| `SunAzimuthDegrees` | 0 up to 360, none at night | Compass direction of the sun; `IsDaylight` is worked out from it | 90 at 06:00, 180 at noon, 15 degrees an hour; night from 18:00 to 06:00, in the host's time zone setting (§6.6) |
| `MoonPhase` | 0 up to 1 | 0 new, 0.5 full | From the date, average lunar cycle |
| `Evaporation` | 0 to 5 | Multiplier on the drying rate in the rules file; 1.0 is normal | 1.0 |
| `SoilNutrients` | 0 to 1 | Richness of the ground; sticky-trap leaves feed the plant when it is poor | 0.3 (poor) |
| `InFloweringSeason` | true/false | Whether a mature perennial may start a flowering cycle | Always true |
| `RainMillimetres` | 0 to 500 | Rain in this hour (Phase 2, `spec/phase-2.md`) | 0 |
| `IsFreezing` | true/false | Whether it is below 0 °C (Phase 2) | Always false |
| `SeedsMaySprout` | true/false | Whether it is the growing season; if not, a seed rests (Phase 2) | Always true |
| `TenDayTemperature` | -100 to 100, or none | Mean temperature in °C of the ten whole days before this one, by which plants of several years rest and wake (Phase 3, ADR 0037) | None |
| `FoodFromSoil` | 0 to 1 | Food that the soil gives in this hour; it never fills the meter above full (Phase 3, ADR 0044) | 0 |
| `WaterFromNeighbours` | -1 to 1 | Water that comes from the soil around in this hour, or below 0 goes there (Phase 3, ADR 0044) | 0 |
| `IsNeighbourStressed` | true or false | Whether a plant right beside it is stressed or worse in this hour (Phase 3, ADR 0044) | false |

**What every adapter guarantees**

- The past is fixed: an answer about an hour already lived never changes. The future is the best current answer and may be revised until it arrives. A change of place or conditions is dated, never overwritten.
- The same instant gives the same answer, whatever was asked before or in what order.
- Calls are synchronous with no I/O; stored data is loaded before the walk.
- Any UTC instant is accepted, and other offsets are refused. At least 14 days ahead is answered.
- A bad or missing value is an error: the catch-up stops and saves nothing.
- Fractional values are rounded to 6 places.
- The port is never told anything about the plant.
- One shared set of contract tests runs against every adapter.

A change to the fixed environment's standard values is treated as a rules change: it applies from each plant's next catch-up.

## 6. Rendering

Status: **Approved** 2026-12-24 (Colin). Choices behind it: `adr/0024-drawing-the-plant.md`

The plant is drawn by code in the browser, as SVG, in the style of a botanical illustration: ink lines and soft colour on a paper background. There are no ready-made pictures. The same plant always looks the same, and no two plants look alike.

### 6.1 What the page is told

The server works out what can be seen and sends only that, with `GET /api/garden` (`GET /api/plant` before Phase 3). It never sends the genome, the random seed, stress numbers, or a trait before it shows.

| Looks | From |
| --- | --- |
| Height in cm, now | `HGT`, how well the plant was kept while it grew, lasting size loss, and age. Poor care stops growth and takes nothing away; only lasting loss does (ADR 0040) |
| Pairs of leaves, side shoots, buds, open flowers, spent flowers, seed pods | Age, flowering, and what was pruned: pruned heads are gone, how many is told too, and new ones grow while the plant flowers (ADR 0040) |
| Leaf form, glands, hairs; flower colour and form | The genes that show |
| Droop and browning, each from 0 to 1 | Condition, damage, and age in the last stage |
| The mutated branch, if it has grown: what is different about it, and whether it was cut | The branch's genome |
| Hidden traits that show at this moment | §6.3 |
| For a shrub (`bush`, empty for an annual): how many stems, how far its leaves are out, how far they have turned, and whether it rests for the winter | Age, waking, and the forecast of its rest (ADR 0037) |
| Day or night | The plant's environment |

The numbers behind the picture, such as how many leaves a height brings, are not part of the versioned rules: they change nothing about how a plant lives.

### 6.2 Growing, ailing and dying

| Moment | What is seen |
| --- | --- |
| `seed` | A seed on the soil |
| `seedling` | Two seed leaves, then the first true leaves |
| `vegetative` | Height, leaves and side shoots increase bit by bit. Each milestone (ADR 0017) can be seen, up to the buds |
| `flowering` | Flowers open one by one up to full bloom. A well-kept plant has more of them. Unpruned ones turn brown |
| `seeding` | Seed pods replace the flowers, and the lowest leaves drop |
| `senescent` | Leaves turn brown and thin out |
| Stressed, wilting, dying | Leaves sink, then the stem tips bend, then all turns brown. Growing stops from wilting on |
| Dead | Stays as it died, brown |
| Dormant | Curled up and grey-brown. No plant can do this in Phase 1 |
| A shrub's year (Phase 3) | Leaves turn red and gold in the two weeks before its rest and drop. Bare twigs with buds in winter, new leaves after it wakes, and more stems each year up to its third (ADR 0037) |

- Growth is smooth. It doesn't wait for the next stage.
- After poor care a plant can end up a little shorter than it was, because its top dies back.
- A mutated branch is a side shoot in the upper half. Cutting it leaves a stub.

### 6.3 Hidden traits

Drawn now are those a plant from the first founder can show in Phase 1. All of them appear on its mutated branch only.

| Trait | What is seen |
| --- | --- |
| Sticky traps | Leaves edged with red hairs, each with a shining drop |
| Glow | Light from the leaves at night in the gene's hue and strength, steady or pulsing |
| Mimicry | Eye-spots, a bee-shaped lip or a moth-wing pattern on the petals, sharper with higher fidelity |
| Touch-closing leaves | Leaves fold when tapped and open again after a while |
| Night scent | Faint curls drifting from the flowers at night |
| Condition-coloured leaves | Leaves change hue while the plant isn't healthy |
| Stress thorns | Thorns grow on the stem once stressed, and stay |

Every other trait is drawn in the phase, or with the founder, that makes it possible. Since Phase 3 plants can be bred, and eight more looks can come up. The page is told of them once they are found, and the front end draws them (`contract/requests/0002-eight-new-looks.md`): iridescent petals, crystal sap, flowers that open only near the full moon, turning after the sun, rattling and popping pods, weeping and corkscrew stems.

### 6.4 Movement

- Always: a slight sway.
- After care: leaves lift when watered, and spent flowers or brown leaves fall when pruned.
- When touched: only leaves that can close do.
- If the device asks for reduced motion, things change without moving.
- Playing back its growth is part of Phase 1b (`spec/phase-1b.md`).

### 6.5 The seed packet

Before planting, each seed shows a packet: its name, a drawing of the plant well kept and in full flower, its flower colour and form, how tall it can get and about how long it lives. All of it is worked out from the genes that show. The height is a range (Colin, 2026-12-31): what well-kept plants of the kind can reach with their natural differences (15% either way at most, ADR 0025), rounded outward to simple steps of up to a tenth, so that it doesn't tell the gene's exact value. A kind that flowers long before it is full-grown says so. The packet doesn't hint at hidden traits.

### 6.6 Day and night

The background is light by day and dark by night, following the plant's own environment. The host has a time zone setting, and the fixed environment's day runs from 06:00 to 18:00 there. It is set before the first real seed is planted.

### 6.7 In words

The drawing carries a description made from the same looks, such as "about 40 cm tall, five pairs of leaves, two red flowers, leaves drooping".

## 7. Gardener interface (Phase 1)

Status: **Approved** 2026-12-24 (Colin). Choices behind it: `adr/0023-gardener-api.md`

A web page that works on a phone first and on a computer too. How the plant itself is drawn is §6; it is also described in words for screen readers. The requests behind the page are listed in ADR 0023.

### 7.1 Signing in

One gardener with one password. The device stays signed in for 30 days after its last visit. Repeated wrong passwords are slowed down. Everything below needs a sign-in.

### 7.2 The plant

| Shown | How |
| --- | --- |
| Stage and age | The stage in words, and days since planting |
| Condition | Healthy, stressed, wilting, dying, dormant or dead, with one sentence on why, such as "dry" or "too much food" |
| Water and food | Two meters from empty to full, with the line where the plant starts to suffer marked. Above full reads "too wet" or "too much food" |
| Next need | When it will next need water and food if nothing is done, as a part of a day ("tomorrow afternoon"). "Now" once the line is crossed. Nothing is said if it is more than 14 days away |
| Winter (a shrub, Phase 3) | When it usually falls asleep and wakes at its place. While it sleeps: that it sleeps and needs nothing, instead of the needs and the care |
| To prune | Spent flowers, damaged growth and a mutated branch, each only when there is one |
| Discoveries | Hidden traits already found |

- Values are worked out to the current minute. The page asks again every minute while it is open, and after each action.
- Times are shown in the device's own time zone.
- Coming stage changes, milestones, mutations and hidden traits are never announced ahead. Stress numbers, genome text and the plant's random seed are never sent to the page.
- If the server can't be reached, the page keeps the last view, says when it is from, and turns the actions off.

### 7.3 Caring for it

| Action | On the page |
| --- | --- |
| Water, feed | One tap, always available, except while a shrub sleeps through the winter. The meters show beforehand if it would be too much; there is no other warning |
| Prune spent flowers, trim damage | One tap, offered when there is something to remove. Pruning when there is nothing is still possible behind a "prune anyway" choice, which says that it cuts healthy growth |
| Cut the mutated branch | Asks first, because it is final |
| Touch | A tap on the plant. Leaves that can close do. Any other tap does nothing and isn't recorded |

A tap that is sent twice counts once. If the plant turns out to have died, the page says so and nothing is recorded.

### 7.4 Planting, and after a death

- With no living plant, the page offers the founder seeds to choose from. Phase 1 has one.
- A plant can have a name of up to 40 characters, given when planting or later, and changed or removed at any time. Without one the page says "your plant".
- A plant that has died stays on the page with its cause of death until a new seed is planted. A living plant can't be thrown away. (Phase 3 changed both: a dead plant stays until its place is cleared, and a living one can be taken out; `spec/phase-3.md`, F7 and F8.)
- Past plants are listed newest first, with their dates, how far they got and what they died of. Each opens its journal.

### 7.5 Journal

What happened to the plant and what the gardener did, newest first, in plain sentences with dates. Since Phase 1b it also has the replay, pressed drawings and the gardener's notes (`spec/phase-1b.md` §2). Once it spans more than one year, it has a heading for each.

### 7.6 Notices

The list of notices, a count of unread ones, and settings by channel, kind and level (ADR 0016). Newest first, up to 100. Opening the list marks what it shows as read, and a notice can be dismissed. Milestones appear in the journal only.

A device can be added to get notices when the page is closed, and removed again. It is told only what still holds: news found late, or answered by care before it was sent, stays in the list but isn't sent. Tapping a notice on a device opens the plant.

One kind isn't about a plant: on the host, the gardener is told when there has been no good backup for more than 26 hours, and again every 7 days while that lasts (ADR 0027).

### 7.7 For everyone

Every meter and state also reads as text, colour is never the only sign, and everything works from a keyboard. When a view opens, or the button just used goes away, the keyboard's place moves to the heading or line that says where the gardener is now. The browser's tab is named after what is on show.

## 8. Persistence

Status: **Approved** 2026-12-24 (Colin)

**Accepted 2026-12-09** (`adr/0005-one-plant-persistence-schema.md`), migration `db/migrations/0001_initial.sql`, SQL Server 2025.

- **Stored:** `gardener`; `genome` (immutable, unique SHA-256 hash, format version, canonical string); `plant` (typed columns for what the database queries, plus a versioned `json` state document owned by the core); `plant_sport` (branch genomes); append-only `care_event` and `plant_event` logs, enforced by triggers; reference tables `life_stage` and `care_action` (code, name, sort order, description; sort order in steps of 10 so a row can be inserted between, migration 0004; rows change only by migration), referenced by foreign keys from `plant.stage` and `care_event.action` (ADR 0011, migration 0003).
- **Gene catalogue (accepted 2026-12-10, `adr/0012-gene-catalogue-in-database.md`):** the catalogue file in the repository is the reviewed source. The migration runner loads each version into immutable catalogue tables; reloading a version with different content is rejected. Each genome references the catalogue version it was made under. The plant core reads the file, never the tables. Tables (accepted 2026-12-10, `adr/0013-gene-catalogue-tables.md`, migration 0005): `catalogue_version` (version, format, SHA-256 content hash, document), `catalogue_locus`, `catalogue_allele`, `catalogue_trait`, `catalogue_trait_requirement`, reference tables `locus_kind`, `locus_role`, `trait_mechanism`; all immutable by trigger. Loaded by the runner through `dbo.load_gene_catalogue` from one file per version (`catalogue/gene-catalogue.vNNNN.json`, never edited once loaded). Version 1 loaded 2026-12-10. Founders: `founder` (code, name, description, sort order in steps of 10, unique `genome_id`), immutable by trigger, loaded by `dbo.load_founder` (ADR 0014, migration 0006).
- **State document (accepted 2026-12-10, `adr/0015-plant-state-format-v1.md`):** `plant.state` format version 1, below. Fractional values are rounded to 6 places at the end of every grid step, saved or not, so a saved and reloaded plant matches one never saved. Times are UTC strings with milliseconds and `Z`; biological durations are whole seconds (`_s`). The core's reader is strict (all keys required, unknown keys rejected) and upgrades older versions on load. The database checks the version and required paths (`ck_plant_state_shape`, migration 0007); value ranges stay in the core. The API returns a view model, never the raw document.

| Path | Type | Meaning |
| --- | --- | --- |
| `needs.hydration`, `needs.nutrients` | number | Meters; above 1 is waterlogged or root burn |
| `condition.band` | string | `healthy`, `stressed`, `wilting`, `dying` (frozen at death; dead is `is_alive = 0`) |
| `condition.stress` | number 0 to 1 | One stress value |
| `condition.average` | number 0 to 1 | Life mean of `1 - stress` per grid step |
| `condition.size_loss` | number 0 to 1 | Lasting share of `HGT` potential lost |
| `development.cycle`, `development.flush` | integer | Flowering cycle; flush 1 or 2 (rebloom) |
| `development.life_rules_version` | integer | Rules file version planted with; its stage shares and milestones apply for life (ADR 0017) |
| `development.deadhead_offset_s`, `development.rebloom_offset_s` | integer | Biological seconds added; their sum is ADR 0010's development offset. For a plant that flowers again and again the second also holds the time since its first flowering (ADR 0037) |
| `pruning.spent_flowers`, `pruning.damaged_growth` | number 0 to 1 | What prune can remove |
| `pruning.removed_branches` | string array | Sport `branch_key`s the gardener cut |
| `dormancy` | object or null | `{ reason, since }`, reason `drought` (Phase 1) |
| `discovered_traits` | string array | Trait codes already announced |
- **Growth (ADR 0040, migration 0022):** three columns beside the document: `size_share`, the share of its full size the plant was given, `pruned_heads`, the heads cut in this flowering, and `new_heads`, those that grew in their place.
- **Single flowers (ADR 0041, migration 0023):** `pollination.head_number` tells which flower bears a pod, from 0 in each flowering. A cut of spent flowers reads which bore one by then, so before it is recorded all pods of the hours before are settled.
- **Time zone of a place (ADR 0042, migration 0024):** `zone.time_zone`, a name such as `America/Los_Angeles`, or null until Open-Meteo has given it. Only for the clock on the page. Clouds, wind and air aren't stored.
- **Growing on (ADR 0043, migration 0025):** `height_seconds` and `node_seconds`, how far a plant's height and nodes have come, because both can wait while it gets older. `height_seconds` is null for a plant saved before this, whose height goes by its age. New notice kind `outgrowing`.
- **Load and catch-up:** read the plant row and its care events at or after `state_as_of` (all of them for a plant still at its start, ADR 0022); the core advances on the step grid (ADR 0001); every write path (care, catch-up save, notice job) first takes an update lock on the plant row and stamps world time inside it (ADR 0017); save the new checkpoint (`row_version` kept as a guard) and insert the `plant_event` rows produced. `next_event_at` is when a catch-up can first produce the event, the end of its step (ADR 0022). The view projects from the checkpoint to now without saving. A read-only advance saves nothing.
- **Notices:** living plants with `next_event_at` due are found through a filtered index. **Accepted 2026-12-10** (`adr/0016-notices.md`, migration 0008): channels `in_app`, `web_push` (Phase 1) and `email` (after G10); 12 notice kinds, each with a category (`care`, `growth`, `discovery`) and a fixed level (`info`, `notable`, `important`, `urgent`); `notice_subscription` rules by channel, scope (all my plants, one plant), category or kind and minimum level, most specific wins, channel defaults when no rule matches; `notice` per recipient (in-app list, read state, unique dedupe key) and `notice_delivery` per email or push device, written in the catch-up transaction and sent by an in-process sender woken by a `Channel<long>`, with retries and `failed` rows as dead letters.
- **Care:** `occurred_at` is the server's world time at receipt, never earlier than what is already saved for the plant (ADR 0022); `client_request_id` makes retries safe.
- All times are UTC `datetimeoffset`, enforced by check constraints.

## 9. Acceptance criteria

Status: **Approved** 2026-12-25 (Colin)

Phase 1 is done when every line below is met. **Proved by** names the test that shows it, or says who tries it by hand. **Met** is the state on 2026-12-25; a test counts only while the whole test run passes.

### 9.1 The plant

| # | Criterion | Proved by | Met |
| --- | --- | --- | --- |
| P1 | A seed planted from a genome lives every stage to a natural death in the fixed environment | `WellKept`, `StagesAndMilestonesComeInOrder` | Yes |
| P2 | The same genome, seed and care give the same life; another seed gives a slightly different one (ADR 0025) | `TheSameSeedGivesTheSameLifeAndAnotherADifferentOne`, `FactorsSpreadAsAgreed` | Yes |
| P3 | When and how often the gardener looks never changes a life, saved and reloaded or not | `VisitsNeverChangeALife`, `SavedVisitsGiveTheSameLifeAsOneWalk` | Yes |
| P4 | The predicted next event is the one that then happens | `PredictionsComeTrue` | Yes |
| P5 | Each care pattern in ADR 0020's results table ends as listed | `CarePatternTests` | Yes |
| P6 | Neglect leads to wilting and then death, and care in time saves the plant | `NoCare`, `RescuedOnDay6` | Yes |
| P7 | Good care shows: a well-kept plant grows taller and flowers more | `CarePatternTests`, `AWellKeptPlantHasMoreFlowers` | Yes |
| P8 | Mutated branches and hidden traits turn up as often as agreed | `FounderHasTheAgreedOdds` | Yes |
| P9 | The plant core refers to no adapter, database or web project | `CoreReferencesOnlyTheRuntime` | Yes |

### 9.2 Keeping it

| # | Criterion | Proved by | Met |
| --- | --- | --- | --- |
| K1 | Care given while a catch-up is being saved is never lost, and care sent twice counts once | `CareIsNeverLostWhenRequestsRace`, `ARepeatedRequestCountsOnce` | Yes |
| K2 | A new database can be built from the migrations alone | The database tests, which start from an empty one | Yes |
| K3 | A backup of the real database has been restored to another name and its plant read back | Tried by hand, steps in `DEPLOYMENT.md` | No |

### 9.3 The page

| # | Criterion | Proved by | Met |
| --- | --- | --- | --- |
| W1 | The gardener can sign in, plant, name, water, feed and prune, and see history and past plants | API tests; tried in a browser against the real API | Yes |
| W2 | Nothing about the plant is shown without signing in, and nothing hidden is ever sent | `NothingIsShownWithoutSigningIn`, `WhatIsHiddenIsNotSent`, `PredictionsGiveNoSurpriseAway` | Yes |
| W3 | Every stage and condition can be seen in the drawing and read in words | `EveryMilestoneCanBeSeen`, the page's drawing tests, `web/preview/` | Yes |
| W4 | Without a connection the page says so, keeps the last view and turns the actions off | Tried in a browser | Yes |
| W5 | Everything can be done from a keyboard, colour is never the only sign, and text has enough contrast | Every view checked 2026-12-25 with axe (WCAG 2.2 AA) and from the keyboard alone. Not listened to with a real screen reader | Yes |
| W6 | The page works on a real phone: sign in, care, and movement without stutter | Colin, on a phone | No |
| W7 | A notice arrives on a real phone while the page is closed, and tapping it opens the plant | Colin, on a phone | No |

### 9.4 In use

| # | Criterion | Proved by | Met |
| --- | --- | --- | --- |
| U1 | It runs on Colin's own host at an https address, following only `DEPLOYMENT.md` | Milestone 1.11 | No |
| U2 | One real plant has lived from seed to death there or on Colin's PC, with no fault that changed its life | Colin's first plant, expected to end around 18 to 20 January 2027 | Under way |
| U3 | No known fault loses data, stops a plant being cared for, or lets someone else in | `KNOWN-GAPS.md` | Yes, none known |

**Not needed for Phase 1:** notices by email (G10), and Phase 1b.

## 10. Glossary

| Term | Meaning |
| --- | --- |
| Gardener | A person who plants and tends plants |
| Arboretum | A shared space of plants; one per H3 region (later phases) |
| Environment port | The single interface through which the plant core sees the world |
| Biological clock | Compressed clock that sets maturation |
| World clock | Real-time clock for seasons and day/night that gates the biological clock |

## Spec changelog

| Version | Date | Change |
| --- | --- | --- |
| 0.1 | 2026-12-09 | Skeleton created from the original handoff |
| 0.1.1 | 2026-12-09 | Settled genome, clock and care context carried over from the handoff |
| 0.1.2 | 2026-12-09 | §2.1 and §2.2: options compared in proposed ADRs 0001 and 0002; recommendations recorded, not decided. Revised same day: pace gene for long-lived plants; predicted next event for notices |
| 0.2.0 | 2026-12-09 | §2.1 and §2.2 answered: ADRs 0001 and 0002 accepted by Colin, with lifespan targets per growth form |
| 0.2.1 | 2026-12-09 | §3.2 points to proposed ADR 0003 (genome sequence encoding) |
| 0.3.0 | 2026-12-09 | §3.2: genome encoding accepted (ADR 0003); novel-trait requirement added, mechanism proposed (ADR 0004) |
| 0.3.1 | 2026-12-09 | §3.2: novel-trait mechanism accepted (ADR 0004) |
| 0.3.2 | 2026-12-09 | §8: points to proposed ADR 0005 (one-plant persistence schema) |
| 0.4.0 | 2026-12-09 | §3.1 and §8 filled in: ADR 0005 accepted (SQL Server 2025, native json); first migration written |
| 0.4.1 | 2026-12-10 | §3.2: points to proposed ADR 0007 (first genome gene catalogue) |
| 0.5.0 | 2026-12-10 | §3.2: first gene catalogue accepted (ADR 0007); G3 closed |
| 0.6.0 | 2026-12-10 | §4 and §4.1 filled: care and neglect accepted (ADR 0008); G4 closed |
| 0.6.1 | 2026-12-10 | §3.2: points to proposed ADR 0009 (more hidden traits, amends ADR 0007) |
| 0.7.0 | 2026-12-10 | §3.2 and §4.1: ADR 0009 accepted (15 more hidden traits, rarity mechanisms, shared budget, resurrection exception) |
| 0.7.1 | 2026-12-10 | §3.3: points to proposed ADR 0010 (life cycle stages, A6); recommendation recorded, not decided |
| 0.8.0 | 2026-12-10 | §3.3 filled: ADR 0010 accepted (six stages, separate alive/condition/dormancy axes, transitions on biological age); §3.2 gains `GF`; A6 closed |
| 0.8.1 | 2026-12-10 | §3.3 and §8: stage and care action codes held in reference tables `life_stage` and `care_action` with foreign keys (ADR 0011 accepted, migration 0003) |
| 0.8.2 | 2026-12-10 | §8: lookup tables use sort_order steps of 10 (migration 0004) |
| 0.9.0 | 2026-12-10 | §8: gene catalogue loaded from the reviewed file into immutable tables; genome references its catalogue version (ADR 0012 accepted) |
| 0.9.1 | 2026-12-10 | §8: points to proposed ADR 0013 (catalogue tables, loader, migration 0005) |
| 0.9.2 | 2026-12-10 | §8: ADR 0013 accepted; catalogue tables listed; migration 0005 applied and catalogue version 1 loaded |
| 0.9.3 | 2026-12-10 | §3.2: points to proposed ADR 0014 (founder genome) |
| 0.10.0 | 2026-12-10 | §3.2 and §8: founder genome `annual-01` accepted (ADR 0014); canonical text rules; `founder` table (migration 0006) |
| 0.10.1 | 2026-12-10 | §3.1 and §8: point to proposed ADR 0015 (plant state document format v1, shape check); recommendation recorded, not decided |
| 0.11.0 | 2026-12-10 | §8: plant state format v1 accepted (ADR 0015); shape check by migration 0007 |
| 0.11.1 | 2026-12-10 | §8: point to proposed ADR 0016 (notices: channels, subscriptions by type, level and scope, delivery outbox); recommendation recorded, not decided |
| 0.12.0 | 2026-12-10 | §1 and §8: notices accepted (ADR 0016: 1B, 2, 3C, 4B with 4C as fallback, 5D); in-app and web push in Phase 1, email later; migration 0008 |
| 0.12.1 | 2026-12-19 | §2.2: points to proposed ADR 0017 (catch-up engine); recommendation recorded, not decided |
| 0.13.0 | 2026-12-19 | §2.2, §8, §9: catch-up engine accepted (ADR 0017); §8 state format v1 gains `development.life_rules_version` in place (migration 0009) |
| 0.13.1 | 2026-12-22 | §1: out-of-scope list points to proposed ADR 0018 (seed seasons and wild hotspots, Phases 2 and 4); not decided, Phase 1 unchanged |
| 0.14.0 | 2026-12-22 | §1: ADR 0018 accepted (seed seasons in Phase 2, wild hotspots in Phase 4); still out of Phase 1 scope |
| 0.14.1 | 2026-12-22 | §5: points to proposed ADR 0019 (environment port contract, A5); recommendation recorded, not decided |
| 0.15.0 | 2026-12-22 | §5 filled: environment port contract accepted (ADR 0019); A5 closed |
| 0.15.1 | 2026-12-22 | §4: points to proposed ADR 0020 (care and stress rates, G11); recommendation recorded, not decided |
| 0.16.0 | 2026-12-24 | §4.2 added and §9 extended: care and stress rates accepted (ADR 0020, 1A, 2C, 3B, 4B); rules file version 1; G11 closed |
| 0.17.0 | 2026-12-24 | §3, §4, §5 and §8 approved by Colin; code for them may start. §6, §7 and §9 still open |
| 0.17.1 | 2026-12-24 | §3.3 corrected to the stage shares ADR 0017 accepted; no change of meaning |
| 0.17.2 | 2026-12-24 | §3: points to proposed ADR 0021 (sports and trait discovery, G12); recommendation recorded, not decided |
| 0.18.0 | 2026-12-24 | §3.2 gains sports and trait discovery (ADR 0021, 1C, 2B, T1 to T7); G12 closed |
| 0.19.0 | 2026-12-24 | §8: catch-up reads care at or after the checkpoint; `next_event_at` is the end of the event's step; care is never dated behind what is saved (ADR 0022); G13 closed |
| 0.19.1 | 2026-12-24 | §1: one living plant at a time (G15); ADR 0022 accepted; §7 points to proposed ADR 0023 (gardener API) |
| 0.20.0 | 2026-12-24 | §7 written (ADR 0023 accepted: 1B, 2B, 3A, R1 to R7) and put forward for approval |
| 0.21.0 | 2026-12-24 | §7 approved by Colin; code for it may start |
| 0.22.0 | 2026-12-24 | §7.4: an optional plant name (Colin, G16; migration 0011) |
| 0.22.1 | 2026-12-24 | §7.6: how the list of notices behaves; its requests are built, in-app only so far |
| 0.23.0 | 2026-12-24 | §7.6: adding devices, and what is sent to them |
| 0.23.1 | 2026-12-24 | §6 points to proposed ADR 0024 (drawing the plant); recommendation recorded, not decided. G18 raised |
| 0.24.0 | 2026-12-24 | §6 drafted (ADR 0024; style 3A chosen by Colin) and put forward for approval |
| 0.24.1 | 2026-12-24 | §6 approved, ADR 0024 accepted. G5, G17 and G18 closed |
| 0.25.0 | 2026-12-24 | The API sends the looks and the seed packet; the fixed day follows `Plants:TimeZone` (§5, §6) |
| 0.25.1 | 2026-12-24 | §7: the page is built; wording only |
| 0.25.2 | 2026-12-24 | §7.6: tapping a notice on a device opens the plant |
| 0.26.0 | 2026-12-24 | §3.2: natural differences between plants (ADR 0025 accepted); G19 closed |
| 0.27.0 | 2026-12-25 | §1: features that keep gardeners engaged, placed in Phases 1b, 3 and 4 (`spec/engagement.md`); Phase 1 unchanged |
| 0.28.0 | 2026-12-25 | §9 drafted with proof for each criterion and put forward for approval |
| 0.28.1 | 2026-12-25 | §7.7: where the keyboard's place goes, and tab names. §9: W5 met |
| 1.0.0 | 2026-12-25 | §9 approved by Colin, and with it every section of the Phase 1 spec |
| 1.1.0 | 2026-12-25 | §7.6: a notice when backups have stopped (ADR 0027) |
| 1.1.1 | 2026-12-25 | §1 and §6.4 point to the approved Phase 1b spec; wording only |
| 1.1.2 | 2026-12-25 | §7.5: the history is now the journal (Phase 1b) |
| 1.1.3 | 2026-12-25 | §5: the three values Phase 2 adds to the port, which don't change the fixed environment |
| 1.1.4 | 2026-12-26 | §1, §6.1 and §7.4 say what Phase 3 changed; no change to Phase 1 |
| 1.1.5 | 2026-12-26 | §5: `TenDayTemperature`, by which the shrub rests; §8: what the rebloom offset holds for a shrub. No change to the annuals (ADR 0037) |
| 1.1.6 | 2026-12-26 | §6.1 and §6.2: how a shrub looks through the year. No change to the annuals (ADR 0037) |
| 1.1.7 | 2026-12-26 | §6.5 and §7: Winterwake on the shelf, its sapling, winter on the page and in notices, journals by year (ADR 0037, `spec/phase-3.md` F30 to F35) |
| 1.1.8 | 2026-12-31 | §6.1: what has grown stays, and pruned flowers are gone and followed by new ones (ADR 0040) |
| 1.1.9 | 2026-12-31 | §6.3: the eight looks that only bred plants can have are sent to the page |
| 1.1.10 | 2026-12-31 | §3.2 and §3.3: genes for each property in place of the growth form (ADR 0039). No change to the annuals |
| 1.1.11 | 2026-12-31 | §6.1 and §7: the page also gets each plant's genes that show, in the plant language (ADR 0039) |
| 1.1.12 | 2026-12-31 | §8: which flower bears a pod (ADR 0041) |
| 1.1.13 | 2026-12-31 | §8: the time zone of a place (ADR 0042) |
| 1.1.14 | 2026-12-31 | §7: a replay also tells the pods of the plant and the flowering of each moment |
| 1.1.15 | 2026-12-31 | §8: how far height and nodes have come, and the notice that a plant outgrows the greenhouse (ADR 0043) |
| 1.1.18 | 2026-12-31 | §3.2, §5: `WRN` can be found in a garden, by `IsNeighbourStressed`. It is false wherever no garden says so, so no life until now changes (ADR 0044, E13) |
| 1.1.17 | 2026-12-31 | §5: `FoodFromSoil` and `WaterFromNeighbours`, which are 0 wherever a garden gives nothing. No life until now changes (ADR 0044) |
| 1.1.16 | 2026-12-31 | §6.5: the seed packet tells a range of heights and whether the plant grows on after its first flower (Colin; G32 closed) |
