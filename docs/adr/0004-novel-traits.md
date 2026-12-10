# 0004. Novel traits: rare mutations and repurposed genes

Date: 2026-12-09 · Status: **Accepted** 2026-12-09 (Colin)

Extends ADR 0003 (genome sequence encoding) and `SPEC.md` §3.2. Closes `KNOWN-GAPS.md` G7.

## Context

**Requirement (Colin, 2026-12-09):** the genetics must allow unusual and potentially random mutations to surface, for example:

- **New capabilities**, such as bioluminescence.
- **Mimicry** of insect, bird or animal features (real examples: bee orchids mimic female bees; some flowers smell of carrion to attract flies).
- **Repurposing** of existing genes in unusual ways. In real carnivorous plants (Venus flytrap, sundew, waterwheel), existing leaf, hair and gland genes were co-opted into traps, sticky tentacles and digestive glands.

The settled genetics shape is "simple dominant/recessive for discrete features, blended for continuous ones, a small mutation rate, fantasy traits inherited by the same rules". Ordinary mutation (ADR 0003) only swaps or nudges alleles the catalogue already lists, so it cannot produce a new capability. Repurposing means a trait that appears only when several genes combine, which goes beyond "simple". **Accepting this ADR therefore amends the settled genetics shape**, with Colin's requirement as the reason (`AGENTS.md`: a change to a settled decision needs an ADR).

## Options

| Option | How it works | For | Against |
| --- | --- | --- | --- |
| **A. Designer-added fantasy traits only** | Novel traits exist only when a designer adds them to a plant's genome | Simplest | Nothing surfaces on its own. Does not meet the requirement |
| **B. Latent loci with rare activation** | Every genome carries latent loci for novel traits (bioluminescence, mimicry, and so on), silent by default. A rare mutation, much rarer than ordinary mutation, turns one on. Once on, it is inherited by the normal dominant/recessive rules | Fits the encoding (latent loci are just silent alleles). Gardeners don't see the list, so a glowing seedling is a genuine surprise. Designers can add new latent traits at any time through the catalogue | Novelty is limited to what designers have imagined (though players can't tell) |
| **C. Compound (repurposed) traits** | The catalogue defines traits that appear only when a set of alleles is present together. For example, a sticky-trap trait could need high trichome density, a glandular secretion allele and a leaf-curl allele. Each piece is ordinary and inheritable; the combination repurposes them | Models co-option the way it happened in carnivorous plants. Breeding has discoveries to chase, since players can work towards a combination without knowing it exists | Amends "simple" genetics (expression depends on several genes). More balancing: a combination must not be too easy or too powerful |
| **D. Open-ended generative mutation** | A mutation invents a brand-new allele with random parameters assembled from feature primitives (shape, pattern, colour, scent, light) | Unbounded surprise | Rendering and balance must cope with anything. Hard to test. Fails the one-person test as the core mechanism |
| **E. B + C, with D limited to parameters** | B and C as above. A novel trait carries a few continuous parameters (glow hue and intensity, what is mimicked, pattern) that mutate and blend like any continuous gene | Surprise of B, discovery of C, variety of D without unbounded rules. Uses only mechanisms the encoding already has | Most catalogue design work of the bounded options |

### Supporting rules (for B, C, E)

- **Rarity tiers.** Ordinary mutation is small per locus. Novel activation is rarer, set per trait (for example, between 1 in 1,000 and 1 in 10,000 seeds). Tuning values, not code.
- **Deterministic.** Drawn from the seeded random source (ADR 0001), so a plant's life still replays exactly.
- **Somatic sports (optional).** Real plants sometimes mutate on one branch ("bud sports"). Allowing a rare somatic mutation would let a novel trait surface on Phase 1's single plant, before breeding exists in Phase 3.
- **Purpose, not just looks.** A novel trait can change how the plant interacts with the environment. Carnivory could feed the plant in nutrient-poor soil, and mimicry could attract pollinators in Phase 4. This needs the environment port to report the relevant inputs (for example soil nutrients). Effects are specified per trait in the spec.
- **A discovery is a notable event.** "Your plant has a mutation" fits the predicted-event notices from ADR 0001.

## One-person test

| Option | Result |
| --- | --- |
| A, B | Pass |
| C | Pass, if combinations are simple "all of these alleles present" rules |
| D | Fail as the core mechanism |
| E | Pass, with the same limit as C |

## Data and schema consequences

Indicative only.

- No new genome storage: latent loci, novel traits and their parameters are all loci in the ADR 0003 string.
- Gene catalogue entries gain: `latent` flag, activation rarity, prerequisite alleles (compound traits), parameters with ranges, and effects.
- Optional `trait_discovery` record (plant, trait, world time, somatic or inherited) for notices and for the gardener's history. It could also record the first plant in a region to show a trait, later.

## Decision

**Accepted by Colin, 2026-12-09: E**, latent loci with rare activation plus compound traits for repurposing, with novel traits carrying mutable parameters. Allow somatic sports so Phase 1 can show a novel trait. The settled "Genetics shape" row in `ARCHITECTURE.md` is amended to add rare novel mutations and compound traits.

## Consequences

- `ARCHITECTURE.md` settled table: "Genetics shape" amended, citing this ADR.
- `SPEC.md` §3.2: catalogue fields, rarity tiers and the first latent and compound traits. Which ones Phase 1 carries joins `KNOWN-GAPS.md` G3.
- `SPEC.md` §5: the environment port may need soil nutrients and similar inputs so novel traits have a purpose.
