# 0014. Founder genome for the first plant

Date: 2026-12-10 · Status: **Proposed**

Writes the Phase 1 founder genome against gene catalogue version 1 (`catalogue/gene-catalogue.v0001.json`, ADR 0013) and decides how founder genomes reach the database. Builds on ADR 0003 (readable diploid strings, format `VA1`, hash), ADR 0005 (immutable `genome` table), ADR 0007 (founder values for the first 18 loci, carnivory one sport away), ADR 0009 (hidden traits silent, M3 carrier at one piece), ADR 0010 (`GF=a`) and ADR 0012/0013 (catalogue versions, `genome.catalogue_version`). Nothing is written to the database or the migrations until Colin approves this ADR.

## Context

Settled and not reopened: the founder values ADR 0007 set for its 18 loci; `GF=a` on both strings (ADR 0010); every M1 and M2 locus silent on both strings with varied parameters, and one recessive piece at one locus per M3 trait (ADR 0009); genomes immutable and unique by SHA-256 hash (ADR 0005); every genome names its catalogue version (ADR 0012).

Not yet pinned: the exact canonical text that is hashed (number formatting, separators, line endings), and how a designer-written founder gets into `genome`. The future plant core's encoder must reproduce the canonical text exactly, so it is fixed here.

## Decision 1: canonical text

| Option | For | Against |
| --- | --- | --- |
| A. Header `VA1`, as ADR 0003 sketched | No change | Two catalogue versions that read a string differently would give the same hash, and `genome.hash` is unique, so the second genome couldn't be stored under its own version |
| **B. Header `VA1 C1`: format version and catalogue version (recommended)** | The hash identifies the genome *as read by* one catalogue version. Share codes carry their version. Extends ADR 0003's header rule without changing anything else | Two characters more per genome |

Rules (with B), all fixed:

- Three lines, LF line endings, UTF-8, no trailing spaces, a final LF: the header, then strand 1, then strand 2.
- Each strand lists every locus of the catalogue version in `sort_order`, as `CODE=value`, separated by single spaces.
- Discrete values are the allele symbol exactly as in the catalogue (case matters).
- Continuous values use the locus's `decimals`, a dot as decimal separator, no thousands separator, no plus sign (`1.00`, `75`, `0.74`).
- Strand 1 is the seed parent, strand 2 the pollen parent. A founder has no parents; the designer chooses.
- Hash: SHA-256 of the canonical text's UTF-8 bytes.

## Decision 2: where the founder lives and how it reaches the database

| Option | For | Against |
| --- | --- | --- |
| A. Repository file only; the first `genome` row is written when the core plants it | No database write now | The founder isn't visible or joinable until planting exists; nothing checks it against the catalogue tables meanwhile |
| B. A SQL migration with the canonical text and a hash computed now | Simple | A hash typed into SQL can drift from what the encoder later computes; a migration can be edited by hand |
| **C. Founder files in the repository, loaded by the runner after the catalogue (recommended)** | Same pattern as the catalogue: the reviewed file is the source and the database holds an immutable copy. The runner checks the founder against its catalogue version (every locus present, in order, alleles known, values in range and formatted), computes the hash, and inserts only if the hash is new, so re-running changes nothing | A small parser in the runner until the core's encoder exists; then the runner uses the core's |

Founder file (`founders/annual-01.json`), never edited once loaded, like a catalogue version:

```json
{
  "code": "annual-01",
  "name": "First annual",
  "description": "Phase 1 founder: red single flowers, cupped hairy leaves. Hidden: yellow and double flowers, glandular leaves one sport from sticky traps, one piece each of sun tracking, rattling pods, weeping form and rebloom.",
  "catalogue_version": 1,
  "strands": [ "PACE=1.00 GF=a ...", "PACE=1.00 GF=a ..." ]
}
```

The runner rejects strands that aren't already canonical, so there is only ever one spelling of a genome.

## Decision 3: naming founders in the database

| Option | For | Against |
| --- | --- | --- |
| A. No name; the genome row only | No migration | `SELECT * FROM genome` shows a hash and a long string; nothing says which is the founder |
| **B. A `founder` table (recommended)** | `code` (natural key, `annual-01`), `name`, `description`, `sort_order` (steps of 10), `genome_id` (FK, unique), `created_at` UTC. Immutable by trigger, like `genome`. Founders are visible and joinable as data | One small table and migration 0006 |

## The founder genome (recommended)

```
VA1 C1
PACE=1.00 GF=a MAT=75 LONG=45 HGT=60 VIG=0.55 DRT=0.40 NUT=0.50 FLC=R FLD=S LFC=c GLD=G TRI=0.74 LUM=0 LUMH=0.45 LUMI=0.50 LUMP=s MIM=0 MIMF=0.30 TCH=0 TCHS=0.35 NFR=0 NFRI=0.60 MOOD=0 MOODH=0.20 THN=0 THNL=0.40 IRI=0 IRII=0.50 XSP=0 XSPH=0.15 MNB=0 RES=0 FRS=0 FRSD=0.30 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=80 LONG=40 HGT=70 VIG=0.50 DRT=0.50 NUT=0.45 FLC=Y FLD=d LFC=c GLD=g TRI=0.78 LUM=0 LUMH=0.60 LUMI=0.40 LUMP=p MIM=0 MIMF=0.40 TCH=0 TCHS=0.55 NFR=0 NFRI=0.45 MOOD=0 MOODH=0.70 THN=0 THNL=0.25 IRI=0 IRII=0.65 XSP=0 XSPH=0.85 MNB=0 RES=0 FRS=0 FRSD=0.55 WRN=0 ANT=0 SUN1=s SUN2=S PODA=r PODD=S FRM=w STF=S RBL1=b RBL2=B
```

The first 13 loci and the glow and mimicry parameters are exactly ADR 0007's founder, with `GF=a` added (ADR 0010). The rest follow ADR 0009.

### What it shows and hides

| Shows | Hides |
| --- | --- |
| Annual, pace 1 | |
| Red, single flowers | Yellow (`FLC` R/Y) and double petals (`FLD` S/d) |
| Cupped, hairy leaves (`TRI` mean 0.76), no glands | Glandular allele (`GLD` G/g): one sport from sticky traps |
| About 65 cm | |
| First flower at about 78 biological days, about 120 in all (about 27 real days, ADR 0010) | |
| Ordinary vigour, drought tolerance and nutrient demand | |
| No novel traits | Every glow, mimicry and other hidden-trait locus silent, with parameters set so the two strands differ (later plants that light up will vary) |
| | One recessive piece each of sun tracking (`SUN1`), rattling pods (`PODA` r), weeping form (`FRM` w) and rebloom (`RBL1`); popping pods and corkscrew form aren't carried at all, so they can only arise by mutation |

None of the M3 traits can appear in Phase 1: each needs its second piece by germline mutation and then breeding.

### Rarity check

ADR 0009 made the hidden-trait parameters and the recessive pieces sport-eligible, so an ordinary sport now picks from 24 loci, not ADR 0007's 9. Sticky traps on this founder therefore come about once in 48 sports, roughly 1 in 960 plants (ADR 0007 estimated 1 in 360). That is still the most reachable discovery and fits Colin's wish that traits surface slowly. If you want it back near 1 in 360, the lever is a sport weighting in the catalogue (a new catalogue version), not the founder.

## One-person test

Pass. One founder file, one small table, a short validation step in the existing runner.

## Rollout (after approval)

1. Write `founders/annual-01.json` and `db/migrations/0006_founder.sql` (`founder` table, immutability trigger, loader procedure `dbo.load_founder` that inserts `genome` and `founder` in one transaction, does nothing if the hash already exists with the same founder, and rejects a reused founder code with a different genome).
2. Runner: after the catalogue, validate each founder against its catalogue version, write the canonical text, hash it, call the loader. `--dry-run` reports.
3. Back up, dry run, apply on a scratch database first (load, reload no-op, altered founder under the same code rejected, UPDATE rejected), then the real database.
4. Commit and push.

## Decision

Pending Colin. Recommended: **1B, 2C, 3B**, with the founder genome above.

## Consequences (once accepted)

- ADR 0003: header rule extended to `VA1 C<catalogue version>`; the canonical text rules above become part of the format.
- `SPEC.md` §3.2 gains the founder genome; §8 the `founder` table.
- Founder files follow the catalogue rule: forward-only, never edited once loaded.
