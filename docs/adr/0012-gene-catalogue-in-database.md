# 0012. Gene catalogue: reviewed file, loaded into immutable tables

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin)

Amends the "catalogue is a file in the repository, not a table" point in ADR 0003 (Data and schema consequences), ADR 0005 (Context) and ADR 0007 (Catalogue entry fields). Reason: Colin works data-first and wants the database to see the catalogue, so genomes can be joined to their trait definitions and a locus can be checked to exist, without losing review of each change and exact replays (2026-12-10). The table design and migration are a separate decision: ADR 0013.

## Context

ADRs 0003, 0005 and 0007 put the gene catalogue in one JSON file versioned with the core. That keeps every change reviewed with the code and gives tests and replays exactly the same catalogue, but the database can't see it: a genome can't be joined to the definitions of its loci, and nothing in the database checks that a locus or allele exists.

What stays settled: the catalogue's content and fields (ADRs 0007, 0009, 0010), genomes as immutable readable strings (ADR 0003, 0005), the plant core reading only through the environment port and never from the database during catch-up, and forward-only changes (ADR 0006).

## Options

| Option | For | Against |
| --- | --- | --- |
| A. JSON file in the repository only (ADRs 0003, 0005, 0007) | Every change reviewed and versioned with the code; tests and replays get exactly the same catalogue | The database can't see it. No join from a genome to its trait definitions; no check that a locus exists |
| B. Versioned tables only | Queryable and joinable; each genome can point to the catalogue version it was made under; a designer tool could edit it later without a release | Versions must be made immutable by hand. Keeping test environments in step takes more effort. Changes are no longer reviewed with the code |
| **C. Hybrid: the file is the reviewed source; the runner loads each version into immutable tables (accepted)** | Review and exact replays from the file; integrity and queries from the tables. Each genome records which version it uses | Two representations; the load must prove they match |

## Decision

**Accepted by Colin, 2026-12-10: C.**

- A designer edits the catalogue file and bumps its version. The change is reviewed with the code.
- On the next run, the migration runner loads that version as new rows: one row for the version, then its loci, alleles and traits.
- Earlier versions are never changed. Existing genomes keep pointing to the version they were made under; new genomes use the latest.
- If a version number is loaded again with different content, the load is rejected, so the file and the database can't drift apart. Loading the same version with the same content again does nothing.
- The plant core still reads the catalogue from the file, never from the database, so catch-up stays independent of any adapter.

## One-person test

Pass. A few tables and one load step in the runner that already exists; no new service.

## Consequences

- ADRs 0003, 0005 and 0007: their "file, not tables" point is marked amended by this ADR.
- `SPEC.md` §3.2 and §8: the catalogue is a reviewed file loaded into immutable catalogue tables; each genome references its catalogue version.
- ADR 0013 sets the tables, the load procedure and migration 0005, for Colin's approval before anything is written or run.
