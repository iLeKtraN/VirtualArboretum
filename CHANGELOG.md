# Changelog

All notable changes to this project's code and documents are recorded here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Code uses [Semantic Versioning](https://semver.org/). The spec carries its own version (`docs/SPEC.md`), recorded here with a `Spec` prefix.

## [Unreleased]

### Added
- .NET solution `VirtualArboretum.slnx`: `VirtualArboretum.Plant.Core` with the environment port (`IEnvironment`, `EnvironmentSnapshot`), `VirtualArboretum.Environment.Fixed` with the standard fixed environment (ADR 0019), and xUnit test projects including shared contract tests for every adapter. Adds `Directory.Build.props` and `global.json`. New test-only dependency: `xunit.v3`.
- Spec §3, §4, §5 and §8 approved by Colin 2026-12-24. Spec v0.17.0, Architecture v0.10.
- ADR `docs/adr/0020-care-and-stress-rates.md`, accepted 2026-12-24 (1A, 2C, 3B, 4B, Q1 to Q4): formulas and starting values for drying, hunger, stress, recovery, over-care, pruning and size, checked against ADR 0008's targets with a throwaway model. Adds `rules/core-rules.v0001.json` (also stage shares and milestones, ADR 0017). Amends ADR 0008 (excess nutrients wash out). Closes G11, raises W10. Spec v0.15.1, v0.16.0.
- ADR `docs/adr/0019-environment-port-contract.md`, accepted 2026-12-22 (1B, 2B, 3B, 4B, 5A, P1 to P8): what the environment port reports, how it is bound to a place, the meaning of evaporation, how firm its answers are, and the standard fixed environment. Clarifies in ADR 0017 that sticky-trap leaves feed in poor soil. Closes A5. Spec v0.14.1, v0.15.0; Architecture v0.9.
- ADR `docs/adr/0018-seed-seasons-and-wild-hotspots.md`, accepted 2026-12-22 (1B, 2B, 3B, 4B, 5C, 6B, 7B, 8B, 9A, 10B), for Phases 2 and 4: seasonal seed and sapling windows, generated wild flora with a minimum density everywhere, and hotspots from parks, gardens, reserves and resorts, never from population. Raises KNOWN-GAPS W7 to W9. Spec v0.13.1, v0.14.0; Architecture v0.8. Phase 1 unchanged.
- ADR `docs/adr/0017-catch-up-engine.md` accepted 2026-12-19 (1C, 2A, 3B, 4A, 5a B, 5b B, 6B, 7B, 8B, 9B, S1 to S6); amends ADRs 0010 and 0015. Migration `db/migrations/0009_life_rules_version.sql` applied 2026-12-19 after scratch checks passed. Spec v0.13.0, Architecture v0.7. Proposed version: what the lazy catch-up engine involves (core pieces, adapters, callers, a life simulator for tuning, proposed order of work in a step) and eight open decisions: step size, care inside a step, display between grid points, life start on the grid, random source and sport timing, prediction, locking, and where care rates live. Decision 9 (added at Colin's request): engagement through the life, recommending shorter early stages and growth milestones inside long stages. Stage shares move to the rules file (8B, Colin agreed); each plant keeps the shares it was planted with. Colin chose an in-place change to state format v1 (`development.life_rules_version`, proposed migration 0009, not written). Raises KNOWN-GAPS G11 and G12. Spec v0.12.1. Not decided.
- ADR `docs/adr/0016-notices.md`, accepted 2026-12-10 (1B, 2, 3C, 4B with 4C as fallback, 5D: tables plus an in-process `System.Threading.Channels` sender). Migration `db/migrations/0008_notices.sql` applied 2026-12-10 after scratch checks passed. Spec v0.12.0. Proposed version: notice channels (in-app, web push, email), notice kinds with categories and levels, subscription rules by channel, scope, type and minimum level (most specific wins), notice and delivery outbox tables, and a proposed migration `0008_notices.sql` (not written or run). Raises KNOWN-GAPS G9 and G10. Spec v0.11.1.
- ADR `docs/adr/0015-plant-state-format-v1.md`, accepted 2026-12-10 (1B, 2B, 3B, 4A, 5B, 6B): `plant.state` format version 1 (fields from ADRs 0008 and 0010 plus lasting size loss, split deadhead/rebloom offsets, removed sport branches, discovered traits), 6-place rounding at every grid step, strict reader, view model at the API. Migration `db/migrations/0007_plant_state_check.sql` adds `ck_plant_state_shape`; applied 2026-12-10 after the ADR's scratch checks passed. Spec v0.10.1, v0.11.0.
- Migration runner requires `--database <name>`: it prints the target and refuses to run unless the connection string's database and `DB_NAME()` after connecting both match.
- ADR `docs/adr/0014-founder-genome.md`, accepted 2026-12-10: founder genome `annual-01` against catalogue version 1, canonical text (`VA1 C1` header). `founders/annual-01.json`; migration `db/migrations/0006_founder.sql` (`founder` table, immutability trigger, `dbo.load_founder`); runner validates founders against their catalogue version and loads them after the catalogue (`--founders <path>`). Applied 2026-12-10. Spec v0.9.3, v0.10.0.
- Migration `db/migrations/0005_gene_catalogue.sql` (ADR 0013, accepted 2026-12-10): catalogue tables, reference tables `locus_kind`, `locus_role`, `trait_mechanism`, immutability triggers, loader procedure `dbo.load_gene_catalogue`, and required `genome.catalogue_version`. Applied to the local database 2026-12-10.
- Gene catalogue version 1, `catalogue/gene-catalogue.v0001.json`: 45 loci, 22 traits (ADRs 0007, 0009, 0010). Mimicry, pods and stem form are one trait per variant (`MIME`/`MIMB`/`MIMM`, `PODR`/`PODX`, `FRMW`/`FRMK`).
- Migration runner loads `catalogue/gene-catalogue.vNNNN.json` after the scripts (`--catalogue <path>`; `--dry-run` reports what would load or be rejected).
- ADR `docs/adr/0012-gene-catalogue-in-database.md`, accepted 2026-12-10: the catalogue file is the reviewed source, loaded by the runner into immutable tables; amends ADRs 0003, 0005 and 0007. Spec v0.9.0.
- ADR `docs/adr/0013-gene-catalogue-tables.md`, accepted 2026-12-10: catalogue tables, `dbo.load_gene_catalogue` loader, genome link and migration 0005. Spec v0.9.1, v0.9.2.
- Migration `db/migrations/0004_sort_order_gaps.sql`: `sort_order` in `life_stage` and `care_action` renumbered to steps of 10 (10, 20, 30...). Convention recorded in `AGENTS.md` and ADR 0011: every lookup table uses steps of 10 so rows can be inserted between. Spec v0.8.2. Applied to the local database 2026-12-10.
- Migration `db/migrations/0003_reference_codes.sql`: reference tables `life_stage` (six stages) and `care_action` (water, feed, prune), foreign keys `fk_plant_life_stage` and `fk_care_event_care_action` replacing check constraints `ck_plant_stage` and `ck_care_event_action`. Applied to the local database 2026-12-10.
- ADR `docs/adr/0011-reference-tables-for-codes.md`, accepted 2026-12-10 (1B, 2A, 3A): amends ADR 0010 Decision 7. Spec v0.8.1.
- Proposed ADR `docs/adr/0010-life-cycle-stages.md` (A6): options for the stage list, growth forms (annual, shrub, tree), transitions, dormancy and death, plus a proposed migration `0002_life_stages.sql` (check constraints on stage, dead plants, care actions), not written or run. Spec v0.7.1. Not decided.
- Proposed ADR `docs/adr/0009-more-hidden-traits.md`: 15 more hidden traits and how they stay rare (single and two-step activation, recessive pieces, shared rarity budget, expression-only triggers, drought dormancy for resurrection plants). Amends ADR 0007. Spec v0.6.1. Not decided.
- Proposed ADR `docs/adr/0007-first-genome-gene-catalogue.md` (G3): options for catalogue breadth, novel traits, dominance, blending, timing genes, parameter encoding, carnivory reachability and sport-eligible loci; recommended 18-locus catalogue, starting tuning values and founder genome. Spec v0.4.1. Not decided.
- Repo-level `nuget.config` allowing `dbup-core` and `dbup-sqlserver` through package source mapping (ADR 0006); the user-level allowlist is unchanged.
- Security pin `System.Security.Cryptography.Pkcs` 10.0.16 in the migrations runner over the vulnerable transitive 9.0.11 (GHSA-846f-f764-76mx, GHSA-2fmv-rv2c-59x7).
- Migration runner `src/VirtualArboretum.Migrations` (DbUp, `dbup-sqlserver` 7.2.0): applies `db/migrations/` in order, journals to `dbo.schema_version`, with `--dry-run`, `--baseline` and `--create-database`.
- ADR `docs/adr/0006-migration-runner.md`, accepted 2026-12-10: DbUp chosen over grate, Flyway, EF Core migrations and an own sqlcmd runner; baseline procedure for the hand-applied 0001. Architecture v0.4.
- `scripts/migrate-mssql-volume.ps1` (moves the local SQL Server container onto a named data volume) and `scripts/upgrade-mssql-image.ps1` (upgrades it to a pinned CU image with a volume snapshot for rollback).
- First migration `db/migrations/0001_initial.sql`: `gardener`, `genome`, `plant`, `plant_sport`, `care_event`, `plant_event`, with immutability triggers and UTC checks (SQL Server 2025).
- `CLAUDE.md` pointer that imports `AGENTS.md`, so Claude Code reads the same instructions as other agents.
- Guidance documents: `README.md`, `AGENTS.md`, `CHANGELOG.md`, and in `docs/`: `ARCHITECTURE.md`, `SPEC.md`, `PLAN.md`, `HANDOFF.md`, `KNOWN-GAPS.md`, `DEPLOYMENT.md`.
- Directory structure: `docs/adr/`, `docs/spec/`, `src/`, `tests/`, `db/migrations/`, `web/`.
- Spec v0.1 skeleton for Phase 1 (One plant).
- Proposed ADRs `docs/adr/0001-ageing-model.md` and `docs/adr/0002-compression-factor.md`: options tables, one-person test and schema consequences for SPEC §2.2 and §2.1. Not decided.

### Changed
- ADR 0010 accepted (life cycle stages; amends ADR 0007 with growth form locus `GF`); Spec v0.8.0 fills §3.3; Architecture v0.5; A6 closed. Migration `db/migrations/0002_life_stages.sql` adds check constraints `ck_plant_stage`, `ck_plant_dead_no_next_event`, `ck_care_event_action`.
- ADR 0009 accepted (more hidden traits, amends ADR 0007); Spec v0.7.0 extends §3.2 and adds the resurrection exception to §4.1.
- ADR 0008 accepted (care and neglect: water, feed, prune; meters and stress bands; natural over-care penalties; care never affects hidden traits); Spec v0.6.0 fills §4 and §4.1; G4 closed.
- ADR 0007 accepted (first genome gene catalogue: 18 loci, `LUM`, `MIM`, compound `CARN`, founder genome, starting tuning values); Spec v0.5.0 fills §3.2; G3 closed.
- ADR 0006: `dbo.schema_version`'s local-time `datetime` `Applied` column accepted as an exception to ADR 0005's UTC rule (DbUp-owned tooling metadata); G8 closed.
- `0001_initial.sql` sets `QUOTED_IDENTIFIER` and `ANSI_NULLS` ON in its header: plain `sqlcmd` defaults `QUOTED_IDENTIFIER` OFF and the filtered indexes failed. No schema change. Applied to the local `VirtualArboretum` database 2026-12-10.
- ADR 0005 accepted (one-plant persistence schema); Spec v0.4.0 fills §3.1 and §8; `AGENTS.md` SQL conventions settled (`snake_case`).
- Proposed ADR `docs/adr/0005-one-plant-persistence-schema.md` (options for state storage, genome table, event history, append-only enforcement, SQL naming; proposed six-table schema). Spec v0.3.2. No migration yet. Updated for SQL Server 2025 (native `json` columns).
- Split the original handoff's content into the guidance documents: vision and background into `README.md`; architecture direction into `docs/ARCHITECTURE.md`; settled genome, clock and care context into `docs/SPEC.md` (Spec v0.1.1); phase descriptions into `docs/PLAN.md`; working-convention origins into `AGENTS.md`; stack and hosting notes into `docs/DEPLOYMENT.md`; risks and sourced assumptions into `docs/KNOWN-GAPS.md`. The handoff itself is unchanged.
- ADR 0004 accepted (novel traits); settled genetics shape amended; Spec v0.3.1, Architecture v0.3.
- ADR 0003 accepted (designers edit; planting from code deferred to Phase 2 as W6). Proposed ADR `docs/adr/0004-novel-traits.md` for rare novel mutations and repurposed genes. Spec v0.3.0.
- Proposed ADR `docs/adr/0003-genome-sequence-encoding.md` (editable, shareable genome sequence) and gap G6; Spec v0.2.1.
- Spec v0.2.0 and Architecture v0.2: ADRs 0001 (ageing model) and 0002 (compression factor) accepted; SPEC §2 answered; settled decisions table gains the ageing model and the compression approach; G1 and G2 closed.
- Spec v0.1.2: §2.1 and §2.2 point to the proposed ADRs and record the recommendations; the per-stage multiplier assumption in §2.1 is replaced by a recommendation (still to decide).
- Moved `Virtual Arboretum — Project Handoff.md` and `.pdf` to `docs/archive/` after verifying every section was migrated.

## [Pre-project] 2026-11-25

### Added
- Original project handoff (`Virtual Arboretum — Project Handoff.md/.pdf`) recording the vision, governing constraint, settled decisions and proposed phasing.
