# 0003. Genome sequence encoding: editable, shareable strings

Date: 2026-12-09 · Status: **Accepted** 2026-12-09 (Colin)

Shapes `SPEC.md` §3.2 (Genome) and how the genome is stored. Closes `KNOWN-GAPS.md` G6. Extended by ADR 0004 (novel traits).

## Context

Colin asked (2026-12-09) whether a custom genome sequence code is reasonable: a string, or set of strings, that can be edited and shared, and that lets traits be defined, mutated, left dormant or be recessive.

Settled decisions it must fit (`ARCHITECTURE.md`):

- **Genome:** present from the first plant; genetic principles applied loosely, with room for fantasy traits.
- **Genetics shape:** simple dominant/recessive for discrete features, blended for continuous ones, a small mutation rate, fantasy traits inherited by the same rules.
- **Travellers:** participation follows the gardener's actual location; seed moves between regions by being carried.
- **Determinism (ADR 0001):** randomness is seeded, so mutation must be replayable.
- **Pace gene (ADR 0002):** the genome carries a continuous pace gene.

## Is it reasonable?

Yes. A plant genome is already a list of genes with two alleles each, so writing it as text is a natural fit, and it makes genomes easy to inspect, test, version and share. Each requested capability maps onto the settled rules:

| Capability | How it fits | Conflict? |
| --- | --- | --- |
| Traits defined | A **gene catalogue** (data, not code) defines each locus: code, kind (discrete or continuous), alleles or range, dominance order, fantasy flag. New traits need a catalogue entry, not a code change | None |
| Recessive | Two strings, one per parent (diploid). Dominance is resolved across the pair at each locus | None, this is the settled shape |
| Mutated | Point mutation: swap an allele symbol, or nudge a continuous value, drawn from a seeded random source | None |
| Dormant | (a) A recessive allele hidden in a carrier, which can reappear in offspring. (b) A **silent allele** that expresses nothing. (c) A locus the current catalogue does not define is kept and inherited but not expressed, so a future catalogue version can "wake" it | None for (a) to (c). A **regulator gene** that switches another gene on or off (epistasis) goes beyond "simple dominant/recessive" and would need an ADR to amend the settled genetics shape. Not recommended now |
| Edited | Fine for designers authoring founder genomes. For gardeners, editing would bypass breeding, which is the point of Phase 3 | Gameplay, not a settled decision. Needs a scope decision (G6) |
| Shared | Sharing a code to **view or compare** a genome is a read-only query and fits the visiting rule | **Planting** from a shared code in another region would bypass the settled traveller rule (seed moves by being carried). Needs a rule before Phase 2 (G6) |

## Options for the encoding

| Option | Example | For | Against |
| --- | --- | --- | --- |
| **A. Readable locus strings (diploid)** | `VA1` header, then one string per parent: `PACE=1.00 FLC=R HGT=0.62 LUM=l` / `PACE=1.00 FLC=r HGT=0.70 LUM=l` | Hand-editable and diffable. Recessive and dormant alleles are visible. Easy to test and to store. Gene order and meaning come from the catalogue | Long strings once there are many genes. Easy to tamper with if gardeners can plant from text |
| **B. Compact share code** | `VA1-7QK2M-H4XPA-…-C9` (binary of A, base32, with checksum) | Short enough to paste or put in a QR code. Checksum catches typos | Not human-editable. A checksum is not protection; signing would be needed if codes become valuable |
| **C. Nucleotide-style sequence** | `ATTGCAGGTA…` decoded through a codon table into genes | Most immersive. Mutations are literal character changes, and unread regions are natural dormant DNA | Much harder to design and balance; a single change can have surprising effects. Editing is meaningless without a decoder. Fails the one-person test for Phase 1 |
| **D. A as canonical, B as share format** | Store and edit A; generate B from it for sharing | Readable where it matters (design, tests, debugging), compact where it matters (sharing). B is a pure function of A, so there is one source of truth | Two formats to version (both carry the same format version) |

### Format rules for A and D

- Starts with a format version (`VA1`), so old genomes stay readable when the format changes.
- Two strings, one inherited from each parent. Loci in catalogue order.
- Unknown loci are preserved, never dropped (dormant option c).
- Inheritance: each parent contributes one string, built by picking one allele per locus (linkage and crossover can wait).
- A genome has a hash, which gives shared codes and lineage a stable identity.

## One-person test

| Option | Result |
| --- | --- |
| A | Pass |
| B | Pass (small encoder and decoder) |
| C | Fail for Phase 1: designing and balancing a codon table is a project of its own |
| D | Pass |

A gardener-facing genome editor is extra scope whichever option is chosen. Phase 1 needs only designer editing of a text file.

## Data and schema consequences

Indicative only.

- `plant.genome` holds the canonical A string, with `genome_format_version` and `genome_hash`. Rules are applied in the core, not in SQL.
- Genes are **not** split into one row per gene. If queries like "all luminescent plants" are needed later, add computed or indexed columns for the traits that matter.
- The gene catalogue is a versioned file in the repository for Phase 1 (config as code). It can move to a table if traits are ever authored in-app. **Amended by ADR 0012 (2026-12-10):** the file stays the reviewed source and each version is loaded into immutable catalogue tables.
- Phase 3 adds a `parentage` record (plant, seed parent, pollen parent) for lineage.
- If planting from shared codes is ever allowed, a `seed` (or seed bank) table tracks where a code came from and which region it is in, so the traveller rule can be enforced.

## Decision

**Accepted by Colin, 2026-12-09: D.** Readable diploid locus strings are the canonical, stored and edited form, driven by a data-defined gene catalogue. A compact checksummed code is generated from them for sharing. Dormancy uses recessive alleles, silent alleles and preserved unknown loci, so no new genetics mechanism is needed. Defer regulator genes, and keep C as a possible later flavour layer rather than the core.

Colin also decided (G6), 2026-12-09:

- **Editing:** designers only, for now.
- **Planting from a code:** a Phase 2 consideration (`KNOWN-GAPS.md` W6). Until then codes can be shared and viewed, not planted.
- **Requirement added:** unusual, rare mutations must be able to surface (bioluminescence, mimicry, repurposed genes as in carnivorous plants). Mechanism in ADR 0004.

## Consequences

- `SPEC.md` §3.2 gains the sequence format, the gene catalogue fields and the dormancy rules; the gene table becomes the first catalogue.
- `ARCHITECTURE.md`: the plant core owns the parser, encoder and catalogue loader (pure code, no I/O beyond what the host passes in).
- The first migration stores the genome as one string column plus version and hash.
