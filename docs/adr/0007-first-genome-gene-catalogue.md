# 0007. First genome: gene catalogue for the Phase 1 plant

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin) · Amended by ADR 0009 (more hidden traits, shared rarity budget) and ADR 0021 (a sport picks only a change that shows)

Answers `KNOWN-GAPS.md` G3 and fills `SPEC.md` §3.2's gene table once accepted. Builds on ADR 0002 (pace gene, stage durations in biological time), ADR 0003 (diploid locus strings, data-defined catalogue, dormancy) and ADR 0004 (latent loci, compound traits, mutable parameters, somatic sports). No code or catalogue file is written until this ADR is accepted.

## Context

Settled and not reopened here:

- **Genetics shape** (amended by ADR 0004): simple dominant/recessive for discrete genes, blended for continuous ones, a small mutation rate, fantasy traits by the same rules, plus latent novel traits with rare activation, compound traits and mutable parameters on novel traits.
- **Encoding** (ADR 0003): two readable locus strings with a `VA1` header; unknown loci are preserved, so loci can be added later without breaking stored genomes.
- **Pace** (ADR 0002): one continuous inheritable pace gene; Phase 1's plant is an annual with pace 1.
- **Somatic sports** (ADR 0004): allowed, so a novel trait can surface on Phase 1's single plant.

What Phase 1 actually uses a gene for: the life cycle timing (Spec §3.3), the care and neglect rules (§4, G4 still open), and what the plant looks like (§6, G5 still open). Phase 1 has one plant and no breeding, so the only way a genome changes during play is a somatic sport. Germline mutation matters from Phase 3. A gene that nothing in Phase 1 reads is cost without benefit, and because unknown loci are preserved, adding loci later is cheap.

Still open and not decided here: the stage list (A6), the care actions and their numbers (G4), rendering (G5), and the environment port inputs (A5).

## Decision 1: how many ordinary loci

| Option | Loci | For | Against |
| --- | --- | --- | --- |
| A. Minimal | ~5: pace, maturity, height, flower colour, one novel trait | Fastest to build and balance | No compound trait is possible. Care has nothing genetic to interact with, so two plants differ only in looks |
| **B. Focused (recommended)** | 12 ordinary + 6 latent-trait loci (table below) | Every locus is read by timing, care or rendering in Phase 1. Includes the three ordinary genes the carnivory compound repurposes. Gives sports and Phase 3 breeding real variation | More balancing than A |
| C. Broad | 30+: also root depth, branching, frost hardiness, scent, fruit, seed size, leaf shape... | Rich from day one | Most loci have nothing to read them until Phase 2 to 4. Balancing and rendering load fails the one-person test for Phase 1 |

## Decision 2: which novel traits Phase 1 carries

| Option | Traits | For | Against |
| --- | --- | --- | --- |
| A. Bioluminescence only | `LUM` latent | Smallest | Doesn't cover mimicry or repurposing, both named in Colin's requirement |
| **B. One of each kind (recommended)** | `LUM` bioluminescence (latent), `MIM` mimicry (latent), `CARN` sticky-trap carnivory (compound, sundew-style) | Covers all three examples in the requirement, and each mechanism in ADR 0004 gets exercised once | Three traits to render and balance |
| C. B plus more | Also carrion scent, colour change, waterwheel-style snap traps, ... | More surprises | Each adds rendering and effect rules. Easy to add later through the catalogue |

Sundew-style sticky traps are recommended over a flytrap or waterwheel snap trap because they need no moving parts, so rendering stays simple.

## Decision 3: dominance for discrete genes

| Option | For | Against |
| --- | --- | --- |
| **A. Complete dominance with an ordered allele series (recommended)** | Exactly the settled shape. A locus can have more than two alleles (red > yellow > white), with the order in the catalogue | No blended-looking colours from discrete genes |
| B. Add incomplete dominance for some loci (red + white gives pink) | Familiar, attractive results in Phase 3 breeding | Amends the settled genetics shape again; needs its own ADR and reason |
| C. Add codominance (both alleles shown, such as bicolour petals) | Visual variety | Same as B, plus rendering for every pair |

B and C can come later with an ADR if Phase 3 breeding feels flat.

## Decision 4: how continuous genes express and mutate

| Option | For | Against |
| --- | --- | --- |
| **A. Mean of the two alleles, clamped to the locus range (recommended)** | The plain meaning of "blended". Easy to test and explain | No hybrid vigour or skew |
| B. Weighted mean per locus | Lets one parent dominate a continuous trait | Another number per locus, and close to dominance by the back door |
| C. Max or min of the two | Simple | Not blending; traits ratchet one way over generations |

Mutation (with A): a continuous allele is nudged by a normal draw with a per-locus spread, then clamped; a discrete allele is swapped for another allele the catalogue lists. Both draw from the seeded random source (ADR 0001).

Glow hue is a 0 to 1 position on a fixed palette (green through cyan to blue, as real bioluminescence is), not a 0 to 360 degree hue, so the plain mean works and no circular-average rule is needed.

## Decision 5: genes for life cycle timing

ADR 0002 puts stage durations in the genome in biological time. The stage list itself is still an assumption (A6).

| Option | Loci | For | Against |
| --- | --- | --- | --- |
| A. One duration locus per stage | ~7 | Full control | Changes whenever the stage list (A6) changes. Many loci to balance for little visible difference |
| B. One lifespan locus; stage shares fixed in the catalogue | 1 | Smallest | Every plant keeps the same rhythm; no early or late bloomers |
| **C. Maturity + longevity (recommended)** | 2: `MAT` (biological days from sowing to first flower), `LONG` (biological days from first flower to death) | Early-flowering and long-flowering plants are visibly different and breedable. Splitting each span into stages is a catalogue rule, so A6 can change without touching genomes | Stage shares within each span are fixed per growth form |

Pace (ADR 0002) multiplies both. The annual targets are met with pace 1 and `MAT` + `LONG` near 120 biological days.

## Decision 6: how novel-trait parameters are written

| Option | Example | For | Against |
| --- | --- | --- | --- |
| **A. Separate loci (recommended)** | `LUM=0 LUMH=0.45 LUMI=0.50` | Each parameter inherits and mutates by the ordinary rules with no special parser. Parameters drift silently while the trait is off, so two plants that light up for the first time glow differently | More loci in the string |
| B. Packed into one locus | `LUM=L:0.45:0.50:s` | Shorter strings | A sub-field grammar in the parser, and the parameters can't inherit independently |

## Decision 7: can carnivory surface in Phase 1?

A compound trait appears only when all its pieces are present. With one plant and no breeding, the founder genome decides how far away it is.

| Option | For | Against |
| --- | --- | --- |
| A. Founder carries none of the pieces | Carnivory is purely a Phase 3 breeding goal | Never seen in Phase 1, so its rules go untested in play |
| **B. Founder is one sport away (recommended)** | Founder carries cupped leaves (`cc`), high trichome density, and the glandular allele hidden in a carrier (`Gg`). A sport that flips the plain allele gives a sticky-trap branch. Rare, but reachable, and the gardener never sees why | Designers must keep founder genomes from being too close to everything |
| C. Founder expresses it | Easy to demo | No surprise. Designers can still author a test founder like this for demos, outside the gardener's game |

## Decision 8: which loci a somatic sport can change

| Option | For | Against |
| --- | --- | --- |
| A. Any locus | Uniform rule | A branch with its own pace or maturity would give one plant two biological clocks, which breaks ADR 0001 and 0002's single biological age |
| **B. Appearance and novel-trait loci only (recommended)** | Fits a plant with one clock and one care state. Sports stay visible, which is what makes them fun | One `somatic` flag per locus in the catalogue |

## Proposed catalogue (recommended options)

Convention: in two-allele loci, upper case is dominant; in a longer series the order is in the catalogue. `0` is the silent allele of a latent trait. Continuous values are decimals.

### Ordinary loci

| Code | Gene | Kind | Alleles or range | Expression | Sport? | Read by | Fantasy? |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `PACE` | Pace | Continuous | 0.25 to 32 (annual 1.00) | Mean | No | Clock (ADR 0002) | Loose genetics |
| `MAT` | Maturity | Continuous | 50 to 120 biological days | Mean | No | Stages (§3.3) | No |
| `LONG` | Longevity | Continuous | 20 to 80 biological days | Mean | No | Stages (§3.3) | No |
| `HGT` | Height potential | Continuous | 20 to 150 cm | Mean | No | Rendering, growth | No |
| `VIG` | Vigour | Continuous | 0 to 1 | Mean | No | Care: recovery from wilting | No |
| `DRT` | Drought tolerance | Continuous | 0 to 1 | Mean | No | Care: how fast it dries out | No |
| `NUT` | Nutrient demand | Continuous | 0 to 1 | Mean | No | Care: how often it needs feeding | No |
| `FLC` | Flower colour | Discrete | `R` red > `Y` yellow > `W` white | Complete dominance | Yes | Rendering | No |
| `FLD` | Petal form | Discrete | `S` single > `d` double | Complete dominance | Yes | Rendering | No |
| `LFC` | Leaf form | Discrete | `F` flat > `c` cupped | Complete dominance | Yes | Rendering; carnivory piece | No |
| `GLD` | Leaf glands | Discrete | `G` plain > `g` glandular (sticky) | Complete dominance | Yes | Rendering; carnivory piece | No |
| `TRI` | Leaf hairs (trichome density) | Continuous | 0 to 1 | Mean | Yes | Rendering, slows drying; carnivory piece | No |

### Latent novel traits and their parameters

| Code | Gene | Kind | Alleles or range | Activation rarity (start) | Phase 1 effect |
| --- | --- | --- | --- | --- | --- |
| `LUM` | Bioluminescence | Discrete, latent | `0` silent; `L` glowing (dominant over `0`) | 1 in 50 sports | Petals and veins glow at night (world clock); small vigour cost |
| `LUMH` | Glow hue | Continuous parameter | 0 to 1 on green to cyan to blue | (drifts silently) | Rendering |
| `LUMI` | Glow intensity | Continuous parameter | 0 to 1 | | Rendering; scales the vigour cost |
| `LUMP` | Glow rhythm | Discrete parameter | `s` steady > `p` pulsing | | Rendering |
| `MIM` | Mimicry | Discrete, latent | `0` silent; `E` eye-spots > `B` bee-shaped lip > `M` moth wing pattern | 1 in 50 sports | Petals carry the mimicked pattern. Pollinator effect waits for Phase 4 |
| `MIMF` | Mimicry fidelity | Continuous parameter | 0 to 1 | (drifts silently) | How convincing the pattern looks |

Mimicry choices cover the requirement's insect, bird and animal features: a bee-shaped lip (bee orchid), moth wing patterning, and eye-spots (the pattern animals and birds read as eyes).

### Compound trait

| Code | Trait | Requires (all) | Effect |
| --- | --- | --- | --- |
| `CARN` | Sticky-trap leaves (sundew-style) | `LFC` cupped (`cc`) and `GLD` glandular (`gg`) and `TRI` at least 0.70 | Leaves glisten with sticky droplets. When soil nutrients are low, the plant gains some nutrients itself, and needs less feeding. Strength scales with `TRI`; on a sport, with the branch's share |

`CARN` has no locus of its own: it is a catalogue rule over ordinary loci, which is what repurposing means in ADR 0004. Its effect needs the environment port to report soil nutrients (A5).

### Starting tuning values

Configuration, not genes. Tuned in play.

| Value | Start | Note |
| --- | --- | --- |
| Germline mutation, per locus per seed | 1 in 200 | Matters from Phase 3 |
| Continuous nudge spread | 5% of the locus range | Pace nudges on a log scale |
| Somatic sport chance | 1 in 20 plant lives | A sport changes one sport-eligible locus by the ordinary rules |
| Share of sports that activate a latent trait | 1 in 50 | So a glowing or mimic branch appears in about 1 in 1,000 plants, inside ADR 0004's 1 in 1,000 to 1 in 10,000 |
| `CARN` trichome threshold | 0.70 | |

On the recommended founder, a sport lands on `GLD`'s plain allele roughly once in every 12 sports, so sticky traps appear in roughly 1 in 240 plants: the most reachable discovery, which suits the "repurposed genes" story.

### Founder genome (Phase 1 plant, recommended)

```
VA1
PACE=1.00 MAT=75 LONG=45 HGT=60 VIG=0.55 DRT=0.40 NUT=0.50 FLC=R FLD=S LFC=c GLD=G TRI=0.74 LUM=0 LUMH=0.45 LUMI=0.50 LUMP=s MIM=0 MIMF=0.30
PACE=1.00 MAT=80 LONG=40 HGT=70 VIG=0.50 DRT=0.50 NUT=0.45 FLC=Y FLD=d LFC=c GLD=g TRI=0.78 LUM=0 LUMH=0.60 LUMI=0.40 LUMP=p MIM=0 MIMF=0.40
```

Expressed: red single flowers, cupped hairy leaves without glands, about 65 cm, first flower at about 78 biological days, about 120 days in all. Hidden: yellow and double flowers, glandular leaves (one sport from sticky traps), and glow and mimicry parameters waiting for an activation.

### Catalogue entry fields

`code`, `name`, `kind` (discrete or continuous), alleles in dominance order or range with precision, `mutation` (swap set or nudge spread), `somatic` (sport-eligible), `latent` with `activation_rarity`, `parameter_of` (for parameter loci), and `effects` (pointing to spec sections). Compound rules: `code`, `requires`, `strength_from`, `effects`. Format: one JSON file versioned with the core (`System.Text.Json`, no new dependency); its version feeds `plant.rules_version` (ADR 0005). **Amended by ADR 0012 (2026-12-10):** one file per version, loaded by the migration runner into immutable catalogue tables (ADR 0013).

## One-person test

| Option set | Result |
| --- | --- |
| Recommended (1B, 2B, 3A, 4A, 5C, 6A, 7B, 8B) | Pass. 18 loci and one compound rule, all read by something in Phase 1. No new mechanism beyond ADRs 0003 and 0004 |
| 1C or 2C | Fail for Phase 1: rendering and balancing load without anything to use it yet |
| 3B or 3C | Pass, but needs an ADR amending the settled genetics shape |

## Data and schema consequences

None. Genomes are already strings in the immutable `genome` table (ADR 0005); sports already have `plant_sport`; a discovery is a `plant_event` of kind `trait_discovered` or `sport_arose`. No migration.

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2B, 3A, 4A, 5C, 6A, 7B, 8B**, with the catalogue, tuning values and founder genome above as starting values, to be tuned in play. Amended by ADR 0009 (more hidden traits) and ADR 0010 (growth form locus `GF`, `a` annual > `s` shrub > `t` tree, not sport-eligible; founder `GF=a` on both strings).

## Consequences

- `SPEC.md` §3.2: gene table replaced by the catalogue above; mutation and rarity values recorded as tuning values. Spec minor version bump.
- `KNOWN-GAPS.md`: G3 closed. `VIG`, `DRT` and `NUT` give G4 (care) its genetic inputs; G4 sets how they are used.
- `SPEC.md` §5 and A5: the environment port must report soil nutrients (for `CARN`) and day or night (for `LUM`, already in the world clock).
- `SPEC.md` §3.3: stage durations become shares of `MAT` and `LONG`, set per growth form in the catalogue, once A6 is settled.
- G5 (rendering) inherits a concrete list of what must be drawn: height, flower colour and form, leaf form, glands, hairs, glow (hue, intensity, rhythm) and three mimicry patterns.
