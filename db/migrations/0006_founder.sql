/*
    0006_founder.sql
    Founder genomes: the founder table and its loader. Source: docs/adr/0014-founder-genome.md (accepted 2026-12-10).
    Target: SQL Server 2025. Forward-only. Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006).
    Founder files (founders/<code>.json) are validated and made canonical by the runner, then passed to dbo.load_founder.
*/
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.founder
(
    code         varchar(32)       NOT NULL,  -- natural key, e.g. annual-01 (the file name)
    name         nvarchar(100)     NOT NULL,
    description  nvarchar(400)     NOT NULL,
    sort_order   smallint          NOT NULL,  -- steps of 10
    genome_id    bigint            NOT NULL,
    created_at   datetimeoffset(3) NOT NULL CONSTRAINT df_founder_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),

    CONSTRAINT pk_founder PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_founder_genome UNIQUE (genome_id),
    CONSTRAINT uq_founder_sort_order UNIQUE (sort_order),
    CONSTRAINT fk_founder_genome FOREIGN KEY (genome_id) REFERENCES dbo.genome (genome_id),
    CONSTRAINT ck_founder_sort_step CHECK (sort_order > 0 AND sort_order % 10 = 0),
    CONSTRAINT ck_founder_created_at_utc CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO

CREATE TRIGGER dbo.trg_founder_immutable ON dbo.founder INSTEAD OF UPDATE, DELETE
AS BEGIN THROW 51030, 'founder rows are immutable (ADR 0014).', 1; END;
GO

CREATE PROCEDURE dbo.load_founder
    @code              varchar(32),
    @name              nvarchar(100),
    @description       nvarchar(400),
    @sort_order        smallint,
    @catalogue_version int,
    @format_version    smallint,
    @hash              binary(32),     -- SHA-256 of @sequence as UTF-8, computed by the runner
    @sequence          nvarchar(max)   -- canonical text: header line and two strands (ADR 0014)
AS
BEGIN
    SET XACT_ABORT ON;
    SET NOCOUNT ON;

    DECLARE @existing_hash binary(32) =
        (SELECT g.hash FROM dbo.founder AS f JOIN dbo.genome AS g ON g.genome_id = f.genome_id WHERE f.code = @code);

    IF @existing_hash = @hash
        RETURN 0;  -- already loaded, same genome
    IF @existing_hash IS NOT NULL
        THROW 51031, 'Founder code already loaded with a different genome. Use a new founder code instead.', 1;

    BEGIN TRANSACTION;

    DECLARE @genome_id bigint = (SELECT genome_id FROM dbo.genome WHERE hash = @hash);
    IF @genome_id IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.genome WHERE genome_id = @genome_id AND catalogue_version = @catalogue_version AND sequence = @sequence)
        THROW 51032, 'A genome with this hash exists with a different catalogue version or sequence.', 1;

    IF @genome_id IS NULL
    BEGIN
        INSERT dbo.genome (hash, format_version, sequence, catalogue_version)
        VALUES (@hash, @format_version, @sequence, @catalogue_version);
        SET @genome_id = SCOPE_IDENTITY();
    END;

    INSERT dbo.founder (code, name, description, sort_order, genome_id)
    VALUES (@code, @name, @description, @sort_order, @genome_id);

    COMMIT TRANSACTION;
    RETURN 1;  -- loaded
END;
GO

COMMIT TRANSACTION;
GO
