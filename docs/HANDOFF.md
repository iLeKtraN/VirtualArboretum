# Handoff

Last updated: 2026-12-25 · Phase 1 (One plant), early build

This is the living status file and the project's ground truth. It outranks anything a chat or agent assumes. Update it at the end of every working session. **(Assumption)** It fills the role the original handoff called `PROJECT-STATUS.md`; rename it if Colin prefers that name.

The original November 2026 handoff (`archive/Virtual Arboretum — Project Handoff.md`) is archived. Its content has been migrated into the guidance documents; the archive copy is the unedited source record.

## Where things stand

- Guidance documents and directory structure created (2026-12-09).
- **Spec v1.0.0, approved** 2026-12-25. Of the acceptance criteria (§9), 17 of 22 are met. Left are a tested restore, a real phone (page and notices), hosting, and the first plant's whole life.
- The solution builds and its tests pass (`dotnet test`): the environment port, the fixed environment and its contract tests, and the core's genetics (`VirtualArboretum.Plant.Core.Genetics`: catalogue, genome, expression), state document (`PlantState`) random source (`RandomSource`), rules file (`CoreRules`) and ageing (`PlantLife`). A plant can live a whole life in the tests. It predicts its next event, and random-schedule tests show visits never change a life. Sports and trait discovery are built too, so the Phase 1 plant core is complete. `PlantStore` (`VirtualArboretum.Persistence.SqlServer`) plants, records care and catches up against SQL Server. `VirtualArboretum.Api` serves it to a signed-in gardener: seeds, planting, the plant at the current minute, care, past plants and history. Events become notices in the same transaction, a job in the API finds plants whose next event has come, and the API lists notices and stores what the gardener wants to hear (in the app and on devices). `PushSender` sends to devices by web push, once the push settings are stored. `GET /api/plant` also sends what can be seen of the plant and `GET /api/seeds` a seed packet, worked out by `PlantLife.Look` and `DescribeSeed`. The plant can be drawn from that in the browser. The page around it is built and runs on Colin's PC; no device has been added yet.
- Local database `VirtualArboretum` exists on the SQL Server 2025 container (`SQLServer2025`, `localhost,1433`, CU11-GDR 17.0.5075.4) with migrations 0001 to 0012 applied (0002 on 2026-12-10: stage, dead-plant and care-action check constraints; 0003 on 2026-12-10: reference tables `life_stage` and `care_action` with foreign keys, replacing the stage and care-action checks, ADR 0011; 0004 on 2026-12-10: lookup `sort_order` renumbered to steps of 10; 0005 on 2026-12-10: gene catalogue tables, loader `dbo.load_gene_catalogue` and `genome.catalogue_version`, ADR 0013). Catalogue version 1 (`catalogue/gene-catalogue.v0001.json`: 45 loci, 67 alleles, 22 traits) is loaded. 0006 on 2026-12-10: `founder` table and `dbo.load_founder`; founder `annual-01` loaded (one genome, catalogue version 1). 0007 on 2026-12-10: `ck_plant_state_shape` on `plant.state` (ADR 0015). 0008 on 2026-12-10: notice lookups and tables (ADR 0016). Migration history is in `dbo.schema_version` (DbUp, ADR 0006); 0001 was baselined into it on 2026-12-10.

## In progress

- Phase 1b (`spec/phase-1b.md`, ADR 0028) **approved** 2026-12-25: 1A, 2B, 3A, 4B, 5B, 6B. The growth replay is built (no migration). Next: the journal (migration 0013), then guesses (0014). Phase 1's open criteria (SPEC §9) go on beside it.
- ADR 0027 (a notice when backups stop) **accepted** 2026-12-25: 1A (the API looks), 2A (a new category); built, Spec v1.1.0. Migration 0012 is applied to the real database.
- ADR 0026 (hosting) **accepted** 2026-12-25: Colin's main PC while developing (Tailscale in front of what runs now), then a separate PC Colin has (containers, Express, backups). Steps for the phone are in `DEPLOYMENT.md`, "On a phone". Open: that PC's processor, memory, and Linux or Windows.
- ADR 0025 (natural differences between plants) **accepted** 2026-12-24: 1B, 2B (5%), I1 to I6; built. No migration.
- ADR 0024 (drawing the plant) **accepted** 2026-12-24: 1A, 2A, 3A (botanical), 4A, 5A, 6B, 7B, D1 to D8; Spec §6 approved. The looks, the seed packet and the time zone setting (`Plants:TimeZone`, America/Los_Angeles) are built, and so are the drawing and the page around it (sign in, planting, care, names, past plants, history). So are notices on the page and the service worker.
- ADR 0023 (the gardener's API) **accepted** 2026-12-24: 1B (one password), 2B (meters, words, predicted needs), 3A (asks every minute), R1 to R7. Spec §7 approved and the API built. Not run on Colin's PC yet; it needs its two settings first (`DEPLOYMENT.md`).
- ADR 0022 (saving plants) **accepted** 2026-12-24 and built: plain SQL through `Microsoft.Data.SqlClient`, and the catch-up details from G13.
- ADR 0021 (sports and trait discovery) **accepted** 2026-12-24: 1C, 2B, T1 to T7; built. Migration `0010_touch_action.sql` passed on a scratch SQL Server 2025 (2026-12-24); applied to the real database the same day (backup `VirtualArboretum-pre-0010-20261224T192041Z.bak`, verified).
- ADR 0020 (care and stress rates) **accepted** 2026-12-24: 1A, 2C (worst need plus half of any other), 3B, 4B, Q1 to Q4. `rules/core-rules.v0001.json` added; G11 closed, W10 raised.
- ADR 0019 (environment port contract) **accepted** 2026-12-22 with all recommended options; A5 closed, Spec §5 filled. Nothing built yet.
- ADR 0018 (seed seasons and wild hotspots) **accepted** 2026-12-22 with all recommended options, for Phases 2 and 4. Nothing to build in Phase 1. W7 to W9 must close before the parts that need them.
- ADR 0017 (catch-up engine) **accepted** 2026-12-19 with all recommended options; migration 0009 applied 2026-12-19 (backup `VirtualArboretum-pre-0009-20261219T223945Z.bak`, verified). Proposed version, lists what the engine involves and nine decisions for Colin (recommended 1C, 2A, 3B, 4A, 5a B, 5b B, 6B, 7B, 8B, 9B engagement milestones; several plants stay in Phase 3, Colin 2026-12-19; plus small rules S1 to S6). Raises G11 (care rates) and G12 (touch-closing discovery). Prerequisites before code: accept 0017, port contract (§5, A5), rates ADR (G11), mark spec sections Approved.
- ADR 0016 (notices) accepted 2026-12-10: 1B, 2 (in-app and web push now, email later), 3C, 4B (4C kept as fallback), 5D (tables plus an in-process `Channel<long>` sender). Migration 0008 applied 2026-12-10. In-app notices and web push are built (2026-12-24). The page's part and the service worker are built too. Left: a try on a real phone, which needs https, and email after G10.
- ADR 0015 (plant state format v1) accepted 2026-12-10. Migration `0007_plant_state_check.sql` applied 2026-12-10 after the three scratch checks passed (ADR 0015 Decision 3 settled: 6-place numbers round-trip unchanged on SQL Server 2025). Spec §3.1 and §8 still to point at the format (ADR 0015 rollout step 3).
- Migration 0001 applied cleanly to the local database: six tables, four immutability triggers, 16 check constraints, 6 foreign keys, 3 `json` columns; a test DELETE on `genome` was rejected as designed.

## Next up

1. Notices to devices on Colin's PC: store the three `Push` settings (`DEPLOYMENT.md`). The API and page run there since 2026-12-24.
   **The first real plant is alive** (planted 2026-12-24, sprouted 2026-12-25). `core-rules.v0001.json` and `Plants:TimeZone` must not change any more: new rules go in a new version file.
2. Point Spec §3.1 and §8 at the plant state format (ADR 0015 rollout step 3), if not already done.
3. Try the page and notices on Colin's phone (W6, W7). Then set up the separate PC with `deploy/` (built; see `DEPLOYMENT.md`), move the plant and test a restore of the real database there (U1, K3).
4. Confirm the stack and the assumptions marked in `ARCHITECTURE.md`, `AGENTS.md` and `DEPLOYMENT.md`.

## Decisions since the original handoff

| Date | Decision | Where recorded |
| --- | --- | --- |
| 2026-12-25 | Looking back: replays worked out from the care log, on a tap; the history becomes a journal with editable notes; three guesses | `adr/0028-looking-back.md` |
| 2026-12-25 | The API tells the gardener when backups have stopped, as a notice in a category of its own | `adr/0027-failed-backup-notice.md` |
| 2026-12-25 | Hosting: main PC now, a separate PC later; private through Tailscale; containers with SQL Server Express | `adr/0026-hosting.md` |
| 2026-12-25 | Engagement features and their principles agreed; replay, journal and guesses in a new Phase 1b, others in Phases 3 and 4 | `spec/engagement.md` |
| 2026-12-24 | Plants with the same genes differ by about 5% in height, flowering day and lifespan; not inherited | `adr/0025-natural-differences.md` |
| 2026-12-24 | Gardener's API: one password, meters and predicted needs, page asks every minute; one living plant at a time | `adr/0023-gardener-api.md` |
| 2026-12-24 | Saving plants: plain SQL through SqlClient, catch-up details | `adr/0022-saving-plants.md` |
| 2026-12-24 | Sports always show, with hidden traits kept rare; first leaf-closing tap recorded as the discovery | `adr/0021-sports-and-trait-discovery.md` |
| 2026-12-24 | Care and stress rates: versioned rules file; worst need sets the pace and any other adds half; watering fills, overflowing only when moist; excess food washes out | `adr/0020-care-and-stress-rates.md` |
| 2026-12-22 | Environment port: seven values an accepted rule reads, bound to a place by the host, evaporation as a multiplier, past answers fixed | `adr/0019-environment-port-contract.md` |
| 2026-12-22 | Seed seasons (Phase 2) and wild flora hotspots (Phase 4): windows always return; minimum density everywhere; hotspots from places, never population; virtual collecting in the current region only | `adr/0018-seed-seasons-and-wild-hotspots.md` |
| 2026-12-10 | Notices: in-app and web push in Phase 1, email later; kinds with category and level; subscription rules, most specific wins; notice plus delivery outbox with a Channels sender | `adr/0016-notices.md` |
| 2026-12-10 | Plant state document format v1: grouped fields, 6-place rounding per grid step, strict reader, version and path check in the database | `adr/0015-plant-state-format-v1.md` |
| 2026-12-10 | Gene catalogue: reviewed file per version, loaded by the runner into immutable tables; genome references its catalogue version | `adr/0012-gene-catalogue-in-database.md` |
| 2026-12-09 | Docs live in `docs/`; `README.md`, `AGENTS.md`, `CLAUDE.md`, `CHANGELOG.md` at the root | This file |
| 2026-12-09 | Root `CLAUDE.md` imports `AGENTS.md` so Claude Code reads the same rules | `CLAUDE.md` |
| 2026-12-09 | Ageing model: lazy checkpointed catch-up, predicted next event for notices | `adr/0001-ageing-model.md` |
| 2026-12-09 | Compression: global factor (~9) plus pace gene; lifespan targets per growth form | `adr/0002-compression-factor.md` |
| 2026-12-09 | Genome encoding: readable diploid strings, catalogue, share code; designers edit; planting from code is Phase 2 | `adr/0003-genome-sequence-encoding.md` |
| 2026-12-09 | Persistence: hybrid state, immutable genome table, append-only logs, `snake_case`, SQL Server 2025 native json | `adr/0005-one-plant-persistence-schema.md` |
| 2026-12-10 | Migration runner: DbUp console project, `dbo.schema_version` journal, baseline for hand-applied 0001 | `adr/0006-migration-runner.md` |
| 2026-12-09 | Novel traits: latent loci with rare activation, compound traits, mutable parameters, somatic sports; amends settled genetics shape | `adr/0004-novel-traits.md` |
| 2026-12-10 | First gene catalogue: 12 ordinary loci, latent glow and mimicry, compound sticky-trap carnivory, complete dominance, mean blending | `adr/0007-first-genome-gene-catalogue.md` |
| 2026-12-10 | Care and neglect: water, feed, prune; stress bands; forgiving timings; no cooldowns; care never affects hidden traits | `adr/0008-care-and-neglect.md` |
| 2026-12-10 | Life cycle: six stages, separate alive/condition/dormancy, `GF` growth form gene, check constraints in migration 0002 | `adr/0010-life-cycle-stages.md` |
| 2026-12-10 | Stage and care action codes as reference tables `life_stage` and `care_action` with foreign keys (amends ADR 0010 Decision 7), migration 0003 | `adr/0011-reference-tables-for-codes.md` |
| 2026-12-10 | 15 more hidden traits; rarity by single or two-step activation or recessive pieces; shared rarity budget; triggers expression-only | `adr/0009-more-hidden-traits.md` |
| 2026-12-09 | Handoff content split into the guidance documents; the handoff stays as the unedited source record | `CHANGELOG.md` |

## Blockers and questions for Colin

- See `KNOWN-GAPS.md`.

## Session log

| Date | Who | Summary |
| --- | --- | --- |
| 2026-12-09 | Claude | Created guidance documents and directory structure |
| 2026-12-09 | Claude | Added `CLAUDE.md`; split the original handoff's content into the guidance documents |
| 2026-12-09 | Claude | Verified migration section by section; moved the handoff `.md` and `.pdf` to `docs/archive/` |
| 2026-12-09 | Claude | Drafted proposed ADRs 0001 (ageing model) and 0002 (compression factor); Spec v0.1.2 |
| 2026-12-09 | Claude | Revised ADRs 0001/0002 after Colin's questions: notices via predicted next event; pace gene for shrubs and trees |
| 2026-12-09 | Claude | Marked ADRs 0001/0002 accepted (Spec v0.2.0, Architecture v0.2); drafted proposed ADR 0003 genome sequence encoding |
| 2026-12-09 | Claude | ADR 0003 accepted; drafted proposed ADR 0004 novel traits; Spec v0.3.0 |
| 2026-12-09 | Claude | ADR 0004 accepted; settled genetics shape amended; Spec v0.3.1 |
| 2026-12-09 | Claude | Drafted proposed ADR 0005 one-plant persistence schema; Spec v0.3.2 |
| 2026-12-09 | Claude | ADR 0005 accepted; wrote `db/migrations/0001_initial.sql`; Spec v0.4.0 |
| 2026-12-10 | Claude | Moved the SQL Server container onto a data volume (`scripts/migrate-mssql-volume.ps1`) and added `scripts/upgrade-mssql-image.ps1`; Colin upgraded it to CU11-GDR |
| 2026-12-10 | Claude | Created local `VirtualArboretum` database and applied migration 0001; added `SET QUOTED_IDENTIFIER ON` / `ANSI_NULLS ON` to its header (filtered indexes failed under sqlcmd's default) |
| 2026-12-10 | Claude | Drafted ADR 0006 migration runner (recommends DbUp, baseline 0001 with `MarkAsExecuted`); Colin accepted DbUp; wrote `src/VirtualArboretum.Migrations` (not yet built) |
| 2026-12-10 | Claude | Built the runner with SDK 11.0.101 (target net10.0); added repo `nuget.config` for DbUp and pinned `System.Security.Cryptography.Pkcs` 10.0.16; backed up to `%USERPROFILE%\VirtualArboretum-backups\VirtualArboretum-pre-baseline-20261210T032444Z.bak`; baselined 0001; fresh build on a scratch database matched, then dropped it; raised G8 |
| 2026-12-10 | Claude | Colin accepted DbUp's local-time journal timestamps as an exception to the UTC rule; recorded in ADR 0006, closed G8 |
| 2026-12-10 | Claude | Drafted proposed ADR 0007 first genome gene catalogue (G3); Spec v0.4.1 |
| 2026-12-10 | Claude | Colin accepted ADR 0007; Spec v0.5.0 §3.2 filled; G3 closed |
| 2026-12-10 | Claude | Drafted ADR 0008 care and neglect; Colin accepted it (Spec v0.6.0, G4 closed). Drafted ADR 0009 more hidden traits; Colin accepted it (Spec v0.7.0) |
| 2026-12-10 | Claude | Drafted proposed ADR 0010 life cycle stages (A6) with proposed migration 0002 (not written); Spec v0.7.1 |
| 2026-12-10 | Claude | Colin accepted ADR 0010 (Spec v0.8.0, Architecture v0.5, A6 closed); wrote and applied `0002_life_stages.sql` with the DbUp runner (tables were empty; dry run showed 1 pending). The runner had no saved connection string; one-off env var used. Set user secret `ConnectionStrings:VirtualArboretum` to avoid this |
| 2026-12-10 | Claude | Mapped login Claude.ai into VirtualArboretum (db_ddladmin, db_datareader, db_datawriter) for the migrations runner; DEPLOYMENT.md connection note updated |
| 2026-12-10 | Claude | Colin accepted ADR 0011 (1B, 2A, 3A; Spec v0.8.1); wrote and applied `0003_reference_codes.sql` with the DbUp runner using the saved user secret (dry run showed only 0003 pending). Login Claude.ai already had REFERENCES on dbo, so nothing was granted. Verified 6 `life_stage` rows, 3 `care_action` rows, both foreign keys trusted, both check constraints gone, 3 rows in `dbo.schema_version` |
| 2026-12-10 | Claude | Colin approved `sort_order` steps of 10 for every lookup table as a standing convention (AGENTS.md, ADR 0011 amended, Spec v0.8.2). Only `life_stage` and `care_action` have `sort_order`. Wrote and applied `0004_sort_order_gaps.sql` with the runner (dry run showed only 0004 pending). Verified `life_stage` 10 to 60, `care_action` 10 to 30, 4 rows in `dbo.schema_version` |
| 2026-12-10 | Claude | Recorded Colin's accepted catalogue-in-database design as ADR 0012 (Spec v0.9.0); drafted ADR 0013 (catalogue tables, loader, migration 0005), which Colin accepted (Spec v0.9.1) |
| 2026-12-10 | Claude | Put the project under git (SHA-256 object format, to match the GitHub repo; `.gitignore` excludes bin/obj and secrets files; secret scan clean) and pushed `main` to the private repo https://github.com/iLeKtraN/VirtualArboretum. A9 closed |
| 2026-12-10 | Claude | Wrote `db/migrations/0005_gene_catalogue.sql`, `catalogue/gene-catalogue.v0001.json` and the runner's catalogue loader. On Colin's PC: clean build; backup `%USERPROFILE%\VirtualArboretum-backups\VirtualArboretum-pre-0005-20261210T050121Z.bak` (verified); `GRANT EXECUTE ON SCHEMA::dbo TO [Claude.ai]` as `sa`; scratch database passed reload no-op, changed-content rejection (51020) and immutability (51012), then dropped; applied 0005 and loaded catalogue version 1. Spec v0.9.2 |
| 2026-12-10 | Claude | Drafted proposed ADR 0014 founder genome (Spec v0.9.3); nothing written to the database |
| 2026-12-10 | Claude | Colin accepted ADR 0014. Wrote `founders/annual-01.json`, `0006_founder.sql` and the runner's founder step. Backup `VirtualArboretum-pre-0006-20261210T053154Z.bak` (verified). **Mistake:** a test helper failed to swap the database name, so 0006 and the founder were applied to the real database before the scratch checks; Colin chose to keep it. Scratch checks then all passed (reload no-op, changed founder rejected 51031, non-canonical value rejected by the runner, UPDATE rejected 51030), scratch genome hash matched the real one, real dry run clean. Helper now prints and confirms the target database before every run. Pushed a414fa0. Spec v0.10.0 |
| 2026-12-10 | Claude | Drafted proposed ADR 0015 plant state format v1 (Spec v0.10.1): consolidated ADR 0008/0010 fields, found four missing ones (lasting size loss, split deadhead/rebloom offsets, removed sport branches, discovered traits), flagged SQL Server json number rounding as a path-independence risk; nothing written to the database |
| 2026-12-10 | Claude | Colin accepted ADR 0015 (1B, 2B, 3B, 4A, 5B, 6B; Spec v0.11.0); wrote `db/migrations/0007_plant_state_check.sql` (not yet applied) |
| 2026-12-10 | Claude | Runner now requires `--database <name>`, prints the target and refuses unless both the connection string and `DB_NAME()` match it (so the 0006 mistake can't recur). Backup `VirtualArboretum-pre-0007-20261210T062119Z.bak` (verified); dry run showed only 0007 pending. Scratch database `VirtualArboretum_scratch_0007` (all seven scripts, catalogue, founder) passed ADR 0015's checks: `JSON_PATH_EXISTS` returns 1 for `$.dormancy` = null; 6-place numbers (0.000001, 0.999999, 0.1, 0.3, 1.5, 0.482113, 123456.654321, 0.000010) came back as identical text; an array, a document missing `condition`, version 2 and an UPDATE dropping `pruning` were all rejected by `ck_plant_state_shape` (547). Scratch dropped. Applied 0007 to `VirtualArboretum`; constraint trusted and enabled, dry run clean |
| 2026-12-10 | Claude | Drafted proposed ADR 0016 notices (Spec v0.11.1): five decisions (phasing, channels, type and level, subscription rules, notice and delivery outbox), eight tables in a proposed migration 0008; raised G9 (notices in Phase 1 scope) and G10 (email relay). Nothing written to the database |
| 2026-12-10 | Claude | Colin accepted ADR 0016 Decisions 1B, 2, 3C, 4B (4C fallback); added Option D (tables plus `System.Threading.Channels`) and E (Channels only) to Decision 5 after his question; 5 still open |
| 2026-12-10 | Claude | Colin chose 5D; ADR 0016 accepted (Spec v0.12.0, G9 closed); wrote `db/migrations/0008_notices.sql` (not applied) |
| 2026-12-10 | Claude | Scratch database `VirtualArboretum_scratch_0008` passed ADR 0016's checks (lookups seeded in steps of 10; scope, target, device, pending and UTC checks rejected with 547; duplicate rule, endpoint, dedupe key and delivery rejected with 2601/2627; 21 FKs and 21 checks trusted); dropped. Backup `VirtualArboretum-pre-0008-20261210T075627Z.bak` (verified). Applied 0008 to `VirtualArboretum` after Colin's yes; 8 rows in `dbo.schema_version`, dry run clean |
| 2026-12-19 | Claude | Drafted proposed ADR 0017 catch-up engine (Spec v0.12.1): components, step order, eight decisions, small rules; found a lost-care race under optimistic concurrency alone (Decision 7) and that `planted_at` must be on the grid for ADR 0015's step count (Decision 4); raised G11, G12. Nothing written to the database |
| 2026-12-19 | Claude | Added Decision 9 (engagement milestones) and moved stage shares to the rules file at Colin's request; Colin chose an in-place change to state format v1. Colin accepted ADR 0017 (Spec v0.13.0, Architecture v0.7); wrote `db/migrations/0009_life_rules_version.sql` (not yet applied) |
| 2026-12-19 | Claude | Scratch database `VirtualArboretum_scratch_0009` (0001 to 0009, catalogue v1, founder) passed: constraint trusted with the new path; v1 document without `life_rules_version` rejected (547), with it accepted; rerunning 0009 with a plant row refused (51040), constraint intact. Dropped. Real dry run shows only 0009 pending. Not yet applied. ADR 0015 example gains `life_rules_version` |
| 2026-12-19 | Claude | Applied 0009 to `VirtualArboretum` after Colin's yes: `dbo.plant` empty; backup `VirtualArboretum-pre-0009-20261219T223945Z.bak` (verified); dry run showed only 0009; 9 rows in `dbo.schema_version`; `ck_plant_state_shape` trusted with the new path; second dry run clean |
| 2026-12-22 | Claude | Drafted proposed ADR 0018 seed seasons and wild hotspots (Spec v0.13.1) after Colin agreed the direction; a "zone" is the already settled region; raised W7, W8, W9. No code or database change |
| 2026-12-22 | Claude | Colin accepted ADR 0018 as recommended (Spec v0.14.0, Architecture v0.8); two rows added to the settled decisions table |
| 2026-12-22 | Claude | Compared Phase 1 scope with main for Colin, then drafted proposed ADR 0019 environment port contract (Spec v0.14.1) at his request. No code or database change |
| 2026-12-22 | Claude | Colin accepted ADR 0019 as recommended (Spec v0.15.0, Architecture v0.9); A5 closed |
| 2026-12-22 | Claude | Drafted proposed ADR 0020 care and stress rates (Spec v0.15.1); values checked with a throwaway hourly model, not kept in the repository. No code or database change |
| 2026-12-24 | Claude | Colin accepted ADR 0020 with a middle option for two unmet needs (2C); model re-run with it; added `rules/core-rules.v0001.json` (Spec v0.16.0). No code or database change |
| 2026-12-24 | Claude | Colin approved Spec §3, §4, §5 and §8 (Spec v0.17.0). Created the solution, the environment port, the fixed environment and their tests; built and tested with SDK 10.0.116 on Linux, not yet on Colin's PC (SDK 11). No database change |
| 2026-12-24 | Claude | Merged the scaffold (PR 7). Built the core's genetics: catalogue reader, genome parser and hash, expression; `annual-01` hashes to the stored 0x9CC6912A...67B7. The migration runner now uses the core to check founders: same output and same refusals as before up to the database connection; not run against a database |
| 2026-12-24 | Claude | Merged the genetics (PR 8). Built `PlantState` (format v1, strict), `RandomSource` (golden values from a separate implementation) and `StepGrid`. No database change |
| 2026-12-24 | Claude | Merged the state format (PR 9). Built `CoreRules` and `PlantLife`: ADR 0020's results table passes as tests, and 400 random care schedules matched the ADR's separate model. Spec v0.17.1 corrects stale stage shares; raised G13 and W11. No database change |
| 2026-12-24 | Claude | Merged ageing (PR 10); Colin confirmed its three care readings (G14). Built `PlantLife.PredictNext` and the path-independence tests. Found that `next_event_at` must hold the end of the event's step (G13). No database change |
| 2026-12-24 | Claude | Merged prediction and path independence (PR 11). Drafted proposed ADR 0021 sports and trait discovery (Spec v0.17.2) after listing every sport the founder can have. No code or database change |
| 2026-12-24 | Claude | Colin accepted ADR 0021 (Spec v0.18.0). Built sports and trait discovery; 400,000 simulated plantings match the agreed odds. Wrote migration 0010 (not applied, not run: no SQL Server where it was written) |
| 2026-12-24 | Claude | Merged sports and discovery (PR 12). Built `PlantStore` and its tests against a throwaway SQL Server 2025 container (17.0.5075.4, the same build as Colin's), where the runner applied 0001 to 0010 from empty. Drafted proposed ADR 0022 (Spec v0.19.0), closed G13, raised G15. The real database was not touched |
| 2026-12-24 | Claude | Merged saving plants (PR 13), which accepted ADR 0022. Applied migration 0010 to the real database at Colin's request: verified backup, dry run showed only 0010, then 4 `care_action` rows and 10 `schema_version` rows. The runner builds and runs on Colin's PC with the plant core. Colin chose one living plant at a time (G15). Drafted ADR 0023, which Colin accepted as recommended; wrote Spec §7 (v0.20.0) |
| 2026-12-24 | Claude | Colin approved Spec §7. Built the API and its tests against a throwaway SQL Server; also ran the published program by hand. Found that founder descriptions give away hidden traits, so they are not sent (G17). No change to the real database |
| 2026-12-24 | Claude | Colin chose optional plant names (G16). Wrote migration 0011 and checked it on a scratch database; not applied to the real one |
| 2026-12-24 | Claude | Merged the API (PR 15). Applied migration 0011 to the real database at Colin's request: backup `VirtualArboretum-pre-0011-20261224T202641Z.bak` verified and copied to the PC, dry run showed only 0011, then `plant.name` and a trusted `ck_plant_name`, 11 `schema_version` rows, still 0 plants. Built in-app notices (ADR 0016) and tested them on a scratch SQL Server; the running program told a plant's news without being asked |
| 2026-12-24 | Claude | Merged in-app notices (PR 16). Built web push with `Lib.Net.Http.WebPush`: deliveries written with the notice, `PushSender` with retries, devices added and removed through the API. Tested on a scratch SQL Server with a stand-in push service that decrypts the messages; not tried against a real push service or phone. No change to the real database |
| 2026-12-24 | Claude | Merged web push (PR 17). Drafted proposed ADR 0024 (drawing the plant) with sketches from a throwaway script; raised G18. Colin chose the botanical style; drafted Spec §6 and approved it. No code or database change |
| 2026-12-24 | Claude | Merged PR 18 (ADR 0024, Spec §6). Built the looks, the seed packet and the time zone setting; tested, also on a scratch SQL Server. No change to the real database |
| 2026-12-24 | Claude | Merged PR 19 (looks, seed packet, time zone). Colin chose TypeScript and Vite without a framework (A3). Built the drawing and its movement; checked in a browser at phone size, not on a real phone |
| 2026-12-24 | Claude | Merged PR 20 (the drawing). Built the page and let the API serve it. Tried in a browser at phone and computer size against the real API and a scratch SQL Server, with a plant moved through time by changing its dates; not on a real phone. No change to the real database |
| 2026-12-24 | Claude | Merged PR 21 (the page). Built notices on the page, their settings and the service worker. Tried in a browser against the real API and a scratch SQL Server with a stand-in for the browser's push service; not with a real push service or phone. Colin asked how alike plants are, chose small natural differences and accepted ADR 0025 (5%); built and tested, also on a scratch SQL Server. No change to the real database |
| 2026-12-25 | Claude | Merged PR 22 (notices on the page, natural differences). Colin stored the settings and runs the arboretum on their PC; the first real plant sprouted. Recorded Colin's endgame goal of a self-sustaining garden (W12), the thought of living parks (W13), and the agreed engagement features (`spec/engagement.md`) |
| 2026-12-25 | Claude | Merged PR 23. Drafted §9 (acceptance criteria) and put it forward for approval |
| 2026-12-25 | Claude | Merged PR 24. Checked every view of the page for accessibility and fixed what fell short (criterion W5) |
| 2026-12-25 | Claude | Merged PR 25. Colin approved §9: Spec v1.0.0. Drafted proposed ADR 0026 (hosting); all 97 database and API tests pass on SQL Server 2025 Express held to 2 GB |
| 2026-12-25 | Claude | Merged PR 26, which accepted ADR 0026. Wrote the steps for reaching the page from a phone |
| 2026-12-25 | Claude | Merged PR 27. Built `deploy/`: containers, nightly backup with a restore check, restore, and the API's host settings. Tried start, planting, backup, restore, a damaged backup, an update and a crash on a scratch database |
| 2026-12-25 | Claude | Merged PR 28. Drafted ADR 0027 (a notice when backups stop); Colin chose 1A and 2A. Built it with migration 0012 (not applied). Tried in the containers on a scratch database: silent with a fresh backup, one notice with an old one |
| 2026-12-25 | Claude | Merged PR 29. Applied migration 0012 to the real database at Colin's request: backup `VirtualArboretum-pre-0012-20261226T030126Z.bak` verified and copied to the PC, dry run showed only 0012, then one new category and one new kind, 12 `schema_version` rows, the plant untouched. The API on the main PC wasn't restarted |
| 2026-12-25 | Claude | Colin asked to begin Phase 1b. Checked with throwaway code that a life can be worked out again exactly from the care log, and made a try-out page. Drafted ADR 0028 and `spec/phase-1b.md`, which Colin approved as recommended. Built the replay and tried it in a browser with keyboard only and with reduced motion, against a scratch database |
