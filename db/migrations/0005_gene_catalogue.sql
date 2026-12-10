/*
    0005_gene_catalogue.sql
    Gene catalogue tables, loader and genome link. Source: docs/adr/0012-gene-catalogue-in-database.md and
    docs/adr/0013-gene-catalogue-tables.md (accepted 2026-12-10).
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
