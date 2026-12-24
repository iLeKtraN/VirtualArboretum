# 0009. More hidden traits, and how they stay rare

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin) · Amended by ADR 0021 (two-step traits take no sport; the first tap that closes leaves is recorded as the care action `touch`)

Amends ADR 0007 (first genome gene catalogue, accepted 2026-12-10). Builds on ADR 0004 (latent loci, compound traits, mutable parameters, somatic sports) and ADR 0008 (care and neglect, accepted 2026-12-10). No code is written until this ADR is accepted.

## Context

**Requirement (Colin, 2026-12-10):** add these hidden traits to the catalogue alongside glow, mimicry and carnivory. Traits should not surface too quickly; some should stay random surprises that turn up over time, mostly generations in.

| Group | Traits |
| --- | --- |
| Senses | Leaves that close when touched (like a mimosa); follows the sun |
| Scent and sound | Night-only fragrance; seed pods that rattle or pop |
| Colour | Leaves that change colour with the plant's condition; frost-patterned leaves; iridescent petals |
| Odd growth | Weeping or corkscrew form; crystal-like sap; flowers that bloom only under a full moon |
| Defence and partners | Thorns that grow only under stress; hosts ant guards; warns its neighbours |
| Lifecycle | A "resurrection" plant that revives after drought; a rare second bloom |

**Why this is an amendment.** ADR 0007 chose a focused catalogue (1B) on the rule that every locus is read by something in Phase 1. Several of these traits need things Phase 1 lacks (frost, other plants, insects), and adding about 23 loci changes the catalogue's size. The reason for the change is Colin's requirement above.

**Assumption.** "A rare double bloom" is read as **reblooming** (a second flush of flowers after the first ends), because double petals are already the ordinary recessive `FLD=d` in ADR 0007. Say if double petals were meant; then it needs no new locus.

Settled and not reopened: the genetics shape as amended by ADR 0004; complete dominance and mean blending (ADR 0007, 3A and 4A); sports change only appearance and novel-trait loci (ADR 0007, 8B).

## Decision 1: when the new traits join

| Option | For | Against |
| --- | --- | --- |
| A. All join now, with full effects in Phase 1 | Everything at once | Frost, ant guards and neighbour warnings have nothing to act on in Phase 1. Rendering and balancing load fails the one-person test |
| **B. All loci join now; each trait's effect switches on in the phase that can support it (recommended)** | Founder genomes, which are immutable once stored (ADR 0005), carry every trait from the first plant, so lineages have them from day one. Hidden parameters drift silently for generations, so the first plants to show a trait vary. Phase 1 builds only the effects it can support | Some loci are carried without effect for a while. Amends ADR 0007's "every locus is read" rule |
| C. Add them to the catalogue later, phase by phase | Smallest Phase 1 | Early lineages lack them, so the first surprises arrive only in plants founded after each addition |

## Decision 2: how each trait stays rare

Three mechanisms, all built from what ADRs 0003 and 0004 already allow:

- **Single activation (M1):** a latent locus with a silent allele, switched on by one rare activation, as with glow and mimicry. Can surface in Phase 1 on a sport, about 1 in 1,000 plants or rarer.
- **Two-step activation (M2):** the silent allele `0` must first mutate to a primed allele `p`, which is still silent, and later to the active allele. Each step is a separate rare activation, so in practice the trait appears only after primed alleles have spread through a lineage. This gives "long dormancy" with no generation counter.
- **Recessive pieces (M3):** like carnivory, but the pieces are recessive alleles with no visible effect on their own, at two loci. The trait shows only when a plant is homozygous at both. It surfaces mainly through breeding (Phase 3).

| Option | For | Against |
| --- | --- | --- |
| A. Single activation (M1) for every trait | One mechanism | Every trait is equally likely to show in Phase 1; nothing is kept for later generations |
| **B. A mix per trait, M1, M2 or M3 (recommended)** | A few traits can surprise early; most wait for generations, as Colin asked. No new mechanism: M2 is an extra silent allele, M3 is a compound rule | Each trait needs its mechanism chosen and tuned |
| C. A generation gate: a trait can't activate until the lineage is N generations deep | Direct control over "generations in" | A new mechanism, and it needs parentage, which arrives in Phase 3. Players could learn the gate and farm generations |

## Decision 3: keeping the total surprise rate fixed as traits are added

| Option | For | Against |
| --- | --- | --- |
| A. Each trait has its own activation rate | Simple per trait | Each trait added raises the total rate. Going from 2 latent traits to about 15 would make some novelty about 7 times as common |
| **B. One shared rarity budget (recommended)** | The chance that a sport activates any latent trait stays at ADR 0007's 1 in 50. Each trait gets a weight that sets its share; rarer traits get smaller weights. Adding traits later never makes surprises more common | Glow and mimicry become somewhat rarer than ADR 0007 set (their share of the budget shrinks) |

## Decision 4: triggers (stress, age, drought, the moon)

Several traits show only under a condition (thorns under stress, fragrance at night, blooming at full moon).

| Option | For | Against |
| --- | --- | --- |
| A. No triggers; a present trait always shows | Simplest | Thorns under stress, night fragrance and moon blooms can't exist |
| **B. Triggers control expression only, never activation (recommended)** | A trait the plant already carries shows only when its condition holds. Care and conditions never change how often a trait arises, which keeps ADR 0008's 8A (no link from care to hidden traits) and stops gardeners farming mutations | Each trigger needs an input the core can see |
| C. Triggers also raise the activation chance | More "reactive" genetics | Gardeners could stress plants to farm traits, and traits would surface faster than intended. Conflicts with the rarity requirement |

## Decision 5: resurrection and death (ADR 0008)

ADR 0008 makes death final once stress reaches 1.

| Option | For | Against |
| --- | --- | --- |
| A. No exception; resurrection only revives from wilting | Keeps one death rule | Every plant already recovers from wilting, so the trait would show nothing |
| **B. Drought-only dormancy (recommended)** | When stress from dryness alone would kill a resurrection plant, it curls up brown and dormant instead, and revives when watered. Death from any other cause (hunger, waterlogging, old age) stays final. Kept rare with M2, because it softens neglect | One exception in the death rule |
| C. Revives even after death | Dramatic | Death is no longer final, which weakens the "neglect leads to death" acceptance criterion |

## Proposed traits (recommended options)

Rarity weights are each trait's share of the shared budget (1 = glow's share). Phase is when the trait's effect is built. Loci are named in ADR 0007's style.

| Trait | Loci | Mechanism | Trigger (expression only) | Weight | Effect built in |
| --- | --- | --- | --- | --- | --- |
| Glow (ADR 0007) | `LUM` + params | M1 | Night | 1 | Phase 1 |
| Mimicry (ADR 0007) | `MIM` + param | M1 | None | 1 | Phase 1 (pollinators Phase 4) |
| Touch-closing leaves | `TCH`, param `TCHS` (closing speed) | M1 | Gardener taps a leaf; reopens over minutes | 1 | Phase 1 |
| Night fragrance | `NFR`, param `NFRI` (strength) | M1 | Night | 1 | Phase 1 |
| Condition-coloured leaves | `MOOD`, param `MOODH` (hue) | M1 | Stress band (ADR 0008) | 1 | Phase 1 |
| Stress thorns | `THN`, param `THNL` (length) | M1 | Stressed or worse; thorns stay once grown | 0.5 | Phase 1 |
| Iridescent petals | `IRI`, param `IRII` (intensity) | M2 | Flowering | 0.5 | Phase 1 |
| Crystal sap | `XSP`, param `XSPH` (hue) | M2 | Shows when pruned | 0.5 | Phase 1 |
| Full-moon bloom | `MNB` | M2 | Flowers open only near full moon | 0.25 | Phase 1 (moon phase from the port) |
| Resurrection | `RES` | M2 | Drought (Decision 5) | 0.25 | Phase 1 |
| Frost-patterned leaves | `FRS`, param `FRSD` (density) | M2 | Frost | 0.5 | Phase 2 (seasons) |
| Warns neighbours | `WRN` | M2 | A nearby plant is stressed | 0.25 | Phase 3 or 4 (other plants) |
| Ant guards | `ANT` | M2 | None; hosts ants that reduce stress from pests | 0.25 | Phase 4 (insects) |
| Follows the sun | `SUN1` `s`, `SUN2` `s` (recessive pieces) | M3 | Daytime | n/a (breeding) | Phase 1 |
| Rattling or popping pods | `PODA` (`r` rattle, `x` pop), `PODD` `d` (dry pod) | M3 | Seeding stage | n/a | Phase 1 |
| Weeping or corkscrew form | `FRM` (`w` weeping, `k` corkscrew), `STF` `f` (flexible stem) | M3 | None | n/a | Phase 1 |
| Rebloom | `RBL1` `b`, `RBL2` `b` | M3 | After the first flowering, only if `condition_average` is good (ADR 0008) | n/a | Phase 1 |

M3 pieces are ordinary, sport-eligible recessive loci with no visible effect alone. M2 traits need two activations, so in practice they appear only in lineages several generations deep. Rebloom's care condition decides whether a plant that already carries the trait shows it. It does not change how often the trait arises (Decision 4).

### Founder genome

- M1 and M2 loci: silent (`0`) on both strings; parameters set to varied values.
- M3 traits: the founder is a carrier at one of the two loci for each trait (for example `SUN1` `S/s`, `SUN2` `S/S`), so the second piece must arise by germline mutation (1 in 200 per locus per seed) before breeding can combine them. This keeps M3 traits a multi-generation discovery.

### Expected rarity (starting values)

| Mechanism | Phase 1 (one plant, sports only) | Over many generations |
| --- | --- | --- |
| M1 | All M1 traits together, including glow and mimicry: about 1 in 1,000 plants, split by weight | Spreads once active, by dominance |
| M2 | Effectively never (needs two activations on one plant) | Appears once primed alleles have spread |
| M3 | Never (needs breeding) | Appears once both recessive pieces meet in one plant |
| Carnivory (ADR 0007) | About 1 in 360 plants, unchanged | Unchanged |

### New inputs

| Input | From | Needed by |
| --- | --- | --- |
| Moon phase | World clock, through the environment port (fixed cycle in the test environment) | Full-moon bloom |
| Sun direction | World clock, through the environment port | Follows the sun |
| Frost | Phase 2 seasons | Frost patterns |
| A tap on a leaf | Gardener interface; a read-only interaction, not a care action, so it writes no `care_event` and changes nothing in the plant's life | Touch-closing leaves |
| Other plants, insects | Phases 3 and 4 | Warns neighbours, ant guards |

### Catalogue fields added to ADR 0007's

`mechanism` (M1, M2, M3), `weight` (share of the rarity budget), `primed_allele` (M2), `trigger` (expression condition), `effect_phase`.

## One-person test

| Option set | Result |
| --- | --- |
| Recommended (1B, 2B, 3B, 4B, 5B) | Pass, with care. About 41 loci in all, but no new genetic mechanism. Phase 1 builds 13 trait effects, most of them rendering only. Rendering (G5) is where this lands, so keep each effect a simple overlay or animation |
| 1A | Fail: effects without anything to act on |
| 2C | Fails until Phase 3; a new mechanism to maintain |

If Phase 1 rendering proves too much, a fallback that keeps the decision: Phase 1 builds the effects for M1 traits only. M2 and M3 traits can't surface in Phase 1 anyway.

## Data and schema consequences

None. All new traits are loci in the genome string (ADR 0003), discoveries are `plant_event` rows, and the catalogue is a versioned file. The founder genome string grows, and the share code grows with it.

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2B, 3B, 4B, 5B**, with the trait table, weights and founder rules above as starting values, to be tuned in play. "Rare double bloom" is read as rebloom (assumption, see Context).

## Consequences

- ADR 0007: catalogue extended; its "every locus is read in Phase 1" rule relaxed to "every locus is read in the phase its effect is built"; latent activation becomes a shared budget. Noted in ADR 0007 with a pointer here.
- `SPEC.md` §3.2: gene table gains the new traits; founder genome updated. Spec minor version bump.
- ADR 0008: death rule gains the drought-dormancy exception for resurrection plants.
- `SPEC.md` §5 and A5: the environment port reports moon phase and sun direction.
- `SPEC.md` §7: the interface lets the gardener tap a leaf (read-only).
- G5 (rendering) gains the Phase 1 effects to draw: closing leaves, scent, leaf colour by condition, thorns, iridescence, crystal sap, moon-timed opening, dormant curl, sun-tracking, pods, weeping and corkscrew forms, rebloom.
