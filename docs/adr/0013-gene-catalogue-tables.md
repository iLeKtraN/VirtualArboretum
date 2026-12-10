# 0013. Gene catalogue tables and loader (migration 0005)

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin)

Sets the table design for ADR 0012 (accepted 2026-12-10: the catalogue file is the reviewed source, loaded into immutable tables). Approved 2026-12-10; migration written as `db/migrations/0005_gene_catalogue.sql`.

## Context

Settled: the hybrid in ADR 0012; catalogue content from ADRs 0007, 0009 and 0010; genomes immutable (ADR 0005); codes as seeded reference tables with foreign keys, sort orders in steps of 10, rows changed only by migrations (ADR 0011, Colin 2026-12-10); `snake_case`, UTC `datetimeoffset` with check constraints (ADR 0005); DbUp runner with journal `dbo.schema_version` (ADR 0006). The runner's login `Claude.ai` has `db_ddladmin`, `db_datareader`, `db_datawriter` and `REFERENCES` on `dbo`.

The `genome` table is empty today, so it can gain a required column without moving data.

## Decision 1: how catalogue versions sit in the repository

The project folder isn't a git repository yet (A9), so an edited file loses its history.

| Option | For | Against |
| --- | --- | --- |
| A. One file, edited in place | One place to look | Old versions survive only in the database. Rebuilding a test database can load only the newest |
| **B. One file per version, never edited once loaded (recommended)** | `catalogue/gene-catalogue.v0001.json`, `v0002`, ... Same rule as migrations: forward-only, never edit an applied one. A fresh database loads every version in order, so old genomes still resolve. The core can read any version a genome names | A designer copies the latest file to start a new version |

## Decision 2: what the tables hold

| Option | For | Against |
| --- | --- | --- |
| A. One row per version, whole document as `json` | Smallest | Little integrity: nothing checks a locus or allele exists; joins need `OPENJSON` every time |
| **B. Typed rows for versions, loci, alleles, traits and trait requirements, plus the whole document kept on the version row (recommended)** | A genome joins to its loci; a trait's requirements are foreign keys to real loci and alleles of the same version, so a typo fails the load. The kept document is the audit copy and holds fields the tables don't type (effects) | Five tables and three small reference tables |
| C. Typed loci and alleles; traits as `json` | Fewer tables | Compound and recessive-piece rules, the part most likely to have a mistake, go unchecked |

## Decision 3: how a version is loaded

| Option | For | Against |
| --- | --- | --- |
| A. The runner inserts the rows itself (C#) | No new permission: the login can already write | The rules (reject reuse, versions only go up) live in C#, so a load by any other route skips them |
| **B. A stored procedure `dbo.load_gene_catalogue` created by migration 0005; the runner calls it (recommended)** | Every rule is in one transaction in the database, whoever calls it, and can be tried from `sqlcmd`. Uses SQL Server's native `OPENJSON` | The login needs `EXECUTE`: a one-time `GRANT EXECUTE ON SCHEMA::dbo TO [Claude.ai]` run as `sa` before 0005 is applied, the same shape as ADR 0011's `REFERENCES` grant. It must come first because the runner calls the procedure in the same run that creates it |
| C. Generate a SQL migration script for each version | DbUp's journal tracks it | A generated script can be edited by hand and drift from the file, which is what the hybrid is meant to stop |

## Decision 4: what the content hash covers

| Option | For | Against |
| --- | --- | --- |
| A. The file's raw bytes | Simplest | A checkout that turns LF into CRLF, or an editor that adds a byte-order mark, changes the hash, and an unchanged version is rejected as "different content" |
| **B. The text with the byte-order mark removed and line endings made LF (recommended)** | Stable across Windows and Linux checkouts and editors. A few lines in the runner | Whitespace changes inside a line still count as a change (fine: a loaded file is never edited) |
| C. Re-serialised canonical JSON | Ignores all formatting | Needs a canonical JSON writer with fixed property order and number formatting; more code to get right |

SHA-256, `binary(32)`, as for genomes.

## Decision 5: rules the loader enforces

All recommended, each with its own error number:

- **Same version, same hash:** do nothing (re-running the runner is safe).
- **Same version, different hash:** reject.
- **New version not greater than every loaded version:** reject, so an old file can't be loaded after a newer one.
- **Version inside the document differs from the version passed:** reject.
- **Any locus, allele or requirement that breaks a constraint or foreign key:** the whole version is rolled back.
- **Catalogue tables reject UPDATE and DELETE** through triggers, as `genome` does.

## Decision 6: the genome's link

| Option | For | Against |
| --- | --- | --- |
| **A. `genome.catalogue_version int NOT NULL`, foreign key to `catalogue_version` (recommended)** | Every genome names the version it was made under, as ADR 0012 requires | Needs version 1 loaded before the first genome is written (the runner does that first) |
| B. Nullable | Allows genomes before any catalogue | A genome with no catalogue can't be read |

The migration checks that `genome` is still empty and stops if not.

## Proposed tables

Reference tables (same shape as `life_stage` and `care_action`, sort orders in steps of 10):

| Table | Rows (code, sort order) |
| --- | --- |
| `locus_kind` | `discrete` 10, `continuous` 20 |
| `locus_role` | `ordinary` 10, `latent` 20, `parameter` 30 |
| `trait_mechanism` | `single_activation` 10 (M1), `two_step_activation` 20 (M2), `recessive_pieces` 30 (M3), `compound` 40 (carnivory) |

**`catalogue_version`**: `catalogue_version` int PK (the file's version) · `format_version` smallint · `content_hash` binary(32) · `document` json · `loaded_at` datetimeoffset(3), UTC.

**`catalogue_locus`**: PK (`catalogue_version`, `code`) · `name` · `kind` FK · `role` FK · `sort_order` smallint (genome string order, steps of 10, unique per version; smallint because 41 loci in steps of 10 pass 255) · `parameter_of` (FK to a locus of the same version, for parameter loci) · `is_somatic` bit · `range_min`, `range_max` decimal(9,4) and `decimals` tinyint (continuous only) · `mutation_spread` decimal(9,4) null · `definition` json (the locus as written in the file). Checks: continuous loci have a range with min below max; discrete loci have none.

**`catalogue_allele`**: PK (`catalogue_version`, `locus_code`, `symbol`) · `name` · `dominance_rank` smallint (10 is most dominant, steps of 10, unique per locus) · `is_silent` bit · `is_primed` bit.

**`catalogue_trait`**: PK (`catalogue_version`, `code`) · `name` · `mechanism` FK · `weight` decimal(6,3) null (share of the rarity budget; required for single and two-step activation, empty otherwise) · `trigger` varchar(32) null · `effect_phase` tinyint (1 to 5) · `definition` json (effects).

**`catalogue_trait_requirement`**: PK (`catalogue_version`, `trait_code`, `locus_code`) · either `allele_symbol` (FK to an allele of that locus and version: the expressed allele must be this one) or `min_value` / `max_value` (for a continuous locus), never both.

**`genome`**: gains `catalogue_version` int NOT NULL, FK.

Requirements are on the *expressed* allele, after dominance. That covers every rule so far: carnivory needs expressed `c` and `g` and `TRI` at least 0.70; glow needs expressed `L`; follow-the-sun needs expressed `s` at both `SUN1` and `SUN2`.

## Catalogue file shape (`format_version` 1)

```json
{
  "version": 1,
  "format_version": 1,
  "loci": [
    { "code": "PACE", "name": "Pace", "kind": "continuous", "role": "ordinary", "sort_order": 10,
      "somatic": false, "range": { "min": 0.25, "max": 32, "decimals": 2 }, "mutation_spread": 0.05 },
    { "code": "GLD", "name": "Leaf glands", "kind": "discrete", "role": "ordinary", "sort_order": 110,
      "somatic": true, "alleles": [
        { "symbol": "G", "name": "Plain", "rank": 10 },
        { "symbol": "g", "name": "Glandular", "rank": 20 } ] },
    { "code": "LUMH", "name": "Glow hue", "kind": "continuous", "role": "parameter", "parameter_of": "LUM",
      "sort_order": 140, "somatic": true, "range": { "min": 0, "max": 1, "decimals": 2 }, "mutation_spread": 0.05 }
  ],
  "traits": [
    { "code": "CARN", "name": "Sticky-trap leaves", "mechanism": "compound", "effect_phase": 1,
      "requires": [ { "locus": "LFC", "allele": "c" }, { "locus": "GLD", "allele": "g" }, { "locus": "TRI", "min": 0.70 } ],
      "effects": { "self_feed_when_nutrients_below": 0.3 } }
  ]
}
```

Version 1 holds everything accepted so far (ADRs 0007, 0009 and 0010's growth-form locus).

## Migration `0005_gene_catalogue.sql`

```sql
/*
    0005_gene_catalogue.sql
    Gene catalogue tables, loader and genome link. Source: docs/adr/0012 and 0013.
    Target: SQL Server 2025. Forward-only. Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006).
*/
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF EXISTS (SELECT 1 FROM dbo.genome)
    THROW 51010, '0005 adds a required catalogue_version to genome; genome must be empty.', 1;
GO

BEGIN TRANSACTION;
GO

/* ------------------------------------------------ reference tables */
CREATE TABLE dbo.locus_kind
(
    code varchar(32) NOT NULL, name nvarchar(50) NOT NULL, sort_order tinyint NOT NULL, description nvarchar(400) NOT NULL,
    CONSTRAINT pk_locus_kind PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_locus_kind_sort_order UNIQUE (sort_order)
);
INSERT dbo.locus_kind (code, name, sort_order, description) VALUES
    ('discrete',   N'Discrete',   10, N'Named alleles; the most dominant one present is expressed.'),
    ('continuous', N'Continuous', 20, N'A number per allele; the mean of the two is expressed, clamped to the range.');

CREATE TABLE dbo.locus_role
(
    code varchar(32) NOT NULL, name nvarchar(50) NOT NULL, sort_order tinyint NOT NULL, description nvarchar(400) NOT NULL,
    CONSTRAINT pk_locus_role PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_locus_role_sort_order UNIQUE (sort_order)
);
INSERT dbo.locus_role (code, name, sort_order, description) VALUES
    ('ordinary',  N'Ordinary',  10, N'Always expressed by the ordinary rules.'),
    ('latent',    N'Latent',    20, N'Silent until a rare activation switches it on.'),
    ('parameter', N'Parameter', 30, N'Tunes a latent trait; drifts silently while the trait is off.');

CREATE TABLE dbo.trait_mechanism
(
    code varchar(32) NOT NULL, name nvarchar(50) NOT NULL, sort_order tinyint NOT NULL, description nvarchar(400) NOT NULL,
    CONSTRAINT pk_trait_mechanism PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_trait_mechanism_sort_order UNIQUE (sort_order)
);
INSERT dbo.trait_mechanism (code, name, sort_order, description) VALUES
    ('single_activation',   N'Single activation',   10, N'One rare activation switches it on (M1, ADR 0009).'),
    ('two_step_activation', N'Two-step activation', 20, N'Silent, then primed, then active: two rare activations (M2, ADR 0009).'),
    ('recessive_pieces',    N'Recessive pieces',    30, N'Shows only when recessive pieces at two loci are both expressed (M3, ADR 0009).'),
    ('compound',            N'Compound',            40, N'Shows when ordinary alleles combine (ADR 0004, 0007).');
GO

/* ------------------------------------------------ catalogue tables */
CREATE TABLE dbo.catalogue_version
(
    catalogue_version int               NOT NULL,
    format_version    smallint          NOT NULL,
    content_hash      binary(32)        NOT NULL,  -- SHA-256 of the file text, BOM removed, LF line endings
    document          json              NOT NULL,  -- the file as loaded (audit copy)
    loaded_at         datetimeoffset(3) NOT NULL CONSTRAINT df_catalogue_version_loaded_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    CONSTRAINT pk_catalogue_version PRIMARY KEY CLUSTERED (catalogue_version),
    CONSTRAINT ck_catalogue_version_positive CHECK (catalogue_version > 0 AND format_version > 0),
    CONSTRAINT ck_catalogue_version_loaded_at_utc CHECK (DATEPART(TZOFFSET, loaded_at) = 0)
);

CREATE TABLE dbo.catalogue_locus
(
    catalogue_version int            NOT NULL,
    code              varchar(16)    NOT NULL,
    name              nvarchar(100)  NOT NULL,
    kind              varchar(32)    NOT NULL,
    role              varchar(32)    NOT NULL,
    sort_order        smallint       NOT NULL,  -- order in the genome string, steps of 10
    parameter_of      varchar(16)    NULL,
    is_somatic        bit            NOT NULL,
    range_min         decimal(9, 4)  NULL,
    range_max         decimal(9, 4)  NULL,
    decimals          tinyint        NULL,  -- decimal places for continuous values
    mutation_spread   decimal(9, 4)  NULL,
    definition        json           NOT NULL,
    CONSTRAINT pk_catalogue_locus PRIMARY KEY CLUSTERED (catalogue_version, code),
    CONSTRAINT uq_catalogue_locus_sort_order UNIQUE (catalogue_version, sort_order),
    CONSTRAINT fk_catalogue_locus_version FOREIGN KEY (catalogue_version) REFERENCES dbo.catalogue_version (catalogue_version),
    CONSTRAINT fk_catalogue_locus_kind FOREIGN KEY (kind) REFERENCES dbo.locus_kind (code),
    CONSTRAINT fk_catalogue_locus_role FOREIGN KEY (role) REFERENCES dbo.locus_role (code),
    CONSTRAINT fk_catalogue_locus_parameter_of FOREIGN KEY (catalogue_version, parameter_of) REFERENCES dbo.catalogue_locus (catalogue_version, code),
    CONSTRAINT ck_catalogue_locus_sort_step CHECK (sort_order > 0 AND sort_order % 10 = 0),
    CONSTRAINT ck_catalogue_locus_range CHECK (
        (kind = 'continuous' AND range_min IS NOT NULL AND range_max IS NOT NULL AND range_min < range_max AND decimals IS NOT NULL)
     OR (kind = 'discrete'   AND range_min IS NULL AND range_max IS NULL AND decimals IS NULL)),
    CONSTRAINT ck_catalogue_locus_parameter CHECK (
        (role = 'parameter' AND parameter_of IS NOT NULL) OR (role <> 'parameter' AND parameter_of IS NULL))
);

CREATE TABLE dbo.catalogue_allele
(
    catalogue_version int           NOT NULL,
    locus_code        varchar(16)   NOT NULL,
    symbol            varchar(8)    COLLATE Latin1_General_100_CS_AS NOT NULL,  -- case matters: G and g are different alleles
    name              nvarchar(100) NOT NULL,
    dominance_rank    smallint      NOT NULL,  -- 10 = most dominant, steps of 10
    is_silent         bit           NOT NULL,
    is_primed         bit           NOT NULL,
    CONSTRAINT pk_catalogue_allele PRIMARY KEY CLUSTERED (catalogue_version, locus_code, symbol),
    CONSTRAINT uq_catalogue_allele_rank UNIQUE (catalogue_version, locus_code, dominance_rank),
    CONSTRAINT fk_catalogue_allele_locus FOREIGN KEY (catalogue_version, locus_code) REFERENCES dbo.catalogue_locus (catalogue_version, code),
    CONSTRAINT ck_catalogue_allele_rank_step CHECK (dominance_rank > 0 AND dominance_rank % 10 = 0)
);

CREATE TABLE dbo.catalogue_trait
(
    catalogue_version int           NOT NULL,
    code              varchar(16)   NOT NULL,
    name              nvarchar(100) NOT NULL,
    mechanism         varchar(32)   NOT NULL,
    weight            decimal(6, 3) NULL,
    trigger_code      varchar(32)   NULL,
    effect_phase      tinyint       NOT NULL,
    definition        json          NOT NULL,
    CONSTRAINT pk_catalogue_trait PRIMARY KEY CLUSTERED (catalogue_version, code),
    CONSTRAINT fk_catalogue_trait_version FOREIGN KEY (catalogue_version) REFERENCES dbo.catalogue_version (catalogue_version),
    CONSTRAINT fk_catalogue_trait_mechanism FOREIGN KEY (mechanism) REFERENCES dbo.trait_mechanism (code),
    CONSTRAINT ck_catalogue_trait_weight CHECK (
        (mechanism IN ('single_activation', 'two_step_activation') AND weight > 0)
     OR (mechanism IN ('recessive_pieces', 'compound') AND weight IS NULL)),
    CONSTRAINT ck_catalogue_trait_phase CHECK (effect_phase BETWEEN 1 AND 5)
);

CREATE TABLE dbo.catalogue_trait_requirement
(
    catalogue_version int           NOT NULL,
    trait_code        varchar(16)   NOT NULL,
    locus_code        varchar(16)   NOT NULL,
    allele_symbol     varchar(8)    COLLATE Latin1_General_100_CS_AS NULL,  -- expressed allele must be this one
    min_value         decimal(9, 4) NULL,
    max_value         decimal(9, 4) NULL,
    CONSTRAINT pk_catalogue_trait_requirement PRIMARY KEY CLUSTERED (catalogue_version, trait_code, locus_code),
    CONSTRAINT fk_catalogue_trait_requirement_trait FOREIGN KEY (catalogue_version, trait_code) REFERENCES dbo.catalogue_trait (catalogue_version, code),
    CONSTRAINT fk_catalogue_trait_requirement_locus FOREIGN KEY (catalogue_version, locus_code) REFERENCES dbo.catalogue_locus (catalogue_version, code),
    CONSTRAINT fk_catalogue_trait_requirement_allele FOREIGN KEY (catalogue_version, locus_code, allele_symbol) REFERENCES dbo.catalogue_allele (catalogue_version, locus_code, symbol),
    CONSTRAINT ck_catalogue_trait_requirement_one_kind CHECK (
        (allele_symbol IS NOT NULL AND min_value IS NULL AND max_value IS NULL)
     OR (allele_symbol IS NULL AND (min_value IS NOT NULL OR max_value IS NOT NULL)))
);
GO

/* ------------------------------------------------ genome link */
ALTER TABLE dbo.genome ADD catalogue_version int NOT NULL
    CONSTRAINT fk_genome_catalogue_version REFERENCES dbo.catalogue_version (catalogue_version);
GO

/* ------------------------------------------------ immutability (same pattern as genome) */
CREATE TRIGGER dbo.trg_catalogue_version_immutable ON dbo.catalogue_version INSTEAD OF UPDATE, DELETE
AS BEGIN THROW 51011, 'catalogue_version rows are immutable (ADR 0013).', 1; END;
GO
CREATE TRIGGER dbo.trg_catalogue_locus_immutable ON dbo.catalogue_locus INSTEAD OF UPDATE, DELETE
AS BEGIN THROW 51012, 'catalogue_locus rows are immutable (ADR 0013).', 1; END;
GO
CREATE TRIGGER dbo.trg_catalogue_allele_immutable ON dbo.catalogue_allele INSTEAD OF UPDATE, DELETE
AS BEGIN THROW 51013, 'catalogue_allele rows are immutable (ADR 0013).', 1; END;
GO
CREATE TRIGGER dbo.trg_catalogue_trait_immutable ON dbo.catalogue_trait INSTEAD OF UPDATE, DELETE
AS BEGIN THROW 51014, 'catalogue_trait rows are immutable (ADR 0013).', 1; END;
GO
CREATE TRIGGER dbo.trg_catalogue_trait_requirement_immutable ON dbo.catalogue_trait_requirement INSTEAD OF UPDATE, DELETE
AS BEGIN THROW 51015, 'catalogue_trait_requirement rows are immutable (ADR 0013).', 1; END;
GO

/* ------------------------------------------------ loader */
CREATE PROCEDURE dbo.load_gene_catalogue
    @catalogue_version int,
    @content_hash      binary(32),
    @document          nvarchar(max)
AS
BEGIN
    SET XACT_ABORT ON;
    SET NOCOUNT ON;

    DECLARE @existing_hash binary(32) =
        (SELECT content_hash FROM dbo.catalogue_version WHERE catalogue_version = @catalogue_version);

    IF @existing_hash = @content_hash
        RETURN 0;  -- already loaded, same content
    IF @existing_hash IS NOT NULL
        THROW 51020, 'Catalogue version already loaded with different content. Bump the version instead.', 1;
    IF @catalogue_version <= ISNULL((SELECT MAX(catalogue_version) FROM dbo.catalogue_version), 0)
        THROW 51021, 'Catalogue version must be greater than every loaded version.', 1;
    IF ISJSON(@document) = 0 OR TRY_CAST(JSON_VALUE(@document, '$.version') AS int) IS DISTINCT FROM @catalogue_version
        THROW 51022, 'Document is not JSON, or its version differs from the version passed.', 1;

    BEGIN TRANSACTION;

    INSERT dbo.catalogue_version (catalogue_version, format_version, content_hash, document)
    VALUES (@catalogue_version, CAST(JSON_VALUE(@document, '$.format_version') AS smallint), @content_hash, @document);

    INSERT dbo.catalogue_locus (catalogue_version, code, name, kind, role, sort_order, parameter_of, is_somatic,
                                range_min, range_max, decimals, mutation_spread, definition)
    SELECT @catalogue_version, l.code, l.name, l.kind, l.role, l.sort_order, l.parameter_of, l.somatic,
           l.range_min, l.range_max, l.decimals, l.mutation_spread, l.definition
    FROM OPENJSON(@document, '$.loci') WITH (
        code varchar(16) '$.code', name nvarchar(100) '$.name', kind varchar(32) '$.kind', role varchar(32) '$.role',
        sort_order smallint '$.sort_order', parameter_of varchar(16) '$.parameter_of', somatic bit '$.somatic',
        range_min decimal(9, 4) '$.range.min', range_max decimal(9, 4) '$.range.max', decimals tinyint '$.range.decimals',
        mutation_spread decimal(9, 4) '$.mutation_spread', definition nvarchar(max) '$' AS JSON) AS l;

    INSERT dbo.catalogue_allele (catalogue_version, locus_code, symbol, name, dominance_rank, is_silent, is_primed)
    SELECT @catalogue_version, l.code, a.symbol, a.name, a.rank, ISNULL(a.silent, 0), ISNULL(a.primed, 0)
    FROM OPENJSON(@document, '$.loci') WITH (code varchar(16) '$.code', alleles nvarchar(max) '$.alleles' AS JSON) AS l
    CROSS APPLY OPENJSON(l.alleles) WITH (
        symbol varchar(8) '$.symbol', name nvarchar(100) '$.name', rank smallint '$.rank',
        silent bit '$.silent', primed bit '$.primed') AS a;

    INSERT dbo.catalogue_trait (catalogue_version, code, name, mechanism, weight, trigger_code, effect_phase, definition)
    SELECT @catalogue_version, t.code, t.name, t.mechanism, t.weight, t.trigger_code, t.effect_phase, t.definition
    FROM OPENJSON(@document, '$.traits') WITH (
        code varchar(16) '$.code', name nvarchar(100) '$.name', mechanism varchar(32) '$.mechanism',
        weight decimal(6, 3) '$.weight', trigger_code varchar(32) '$.trigger', effect_phase tinyint '$.effect_phase',
        definition nvarchar(max) '$' AS JSON) AS t;

    INSERT dbo.catalogue_trait_requirement (catalogue_version, trait_code, locus_code, allele_symbol, min_value, max_value)
    SELECT @catalogue_version, t.code, r.locus, r.allele, r.min_value, r.max_value
    FROM OPENJSON(@document, '$.traits') WITH (code varchar(16) '$.code', requires nvarchar(max) '$.requires' AS JSON) AS t
    CROSS APPLY OPENJSON(t.requires) WITH (
        locus varchar(16) '$.locus', allele varchar(8) '$.allele',
        min_value decimal(9, 4) '$.min', max_value decimal(9, 4) '$.max') AS r;

    COMMIT TRANSACTION;
    RETURN 1;  -- loaded
END;
GO

COMMIT TRANSACTION;
GO
```

## Runner change (written after approval)

After DbUp applies the scripts, the runner reads `catalogue/gene-catalogue.v*.json` in version order, removes any byte-order mark, makes line endings LF, computes SHA-256 and calls `dbo.load_gene_catalogue` for each. `--dry-run` reports which versions would load or would be rejected, without loading. A rejected version stops the run with the error.

## One-person test

Pass. Eight small tables, one procedure, a few lines in the existing runner. No new dependency or service.

## Rollout (after approval)

1. Write `db/migrations/0005_gene_catalogue.sql` as above and `catalogue/gene-catalogue.v0001.json` from ADRs 0007, 0009 and 0010.
2. Change the runner as above.
3. Back up the database, as before the 0001 baseline.
4. Run once as `sa`, before applying: `GRANT EXECUTE ON SCHEMA::dbo TO [Claude.ai];` (granting on the procedure alone would have to wait until 0005 had created it, and the same run calls it). Noted in `DEPLOYMENT.md`.
5. Dry run, then apply. Check that catalogue version 1 loaded, that loading it again does nothing, and that a changed copy under the same version is rejected (on a scratch database).

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2B, 3B, 4B, 5 (all rules), 6A**, with the tables, file shape and migration above.

Note from writing version 1: a requirement row names one allele, so a trait with variants is one catalogue trait per variant. Mimicry is `MIME`, `MIMB` and `MIMM` (eye-spots, bee lip, moth wing), sharing mimicry's weight of 1 between them; pods are `PODR` and `PODX`; form is `FRMW` and `FRMK`. The loci are unchanged.

## Consequences

- `SPEC.md` §8 lists the catalogue tables; `ARCHITECTURE.md` notes the loader; `DEPLOYMENT.md` notes the `EXECUTE` grant.
- A new catalogue version is a new file and a runner run; no migration, unless the file format itself changes.
