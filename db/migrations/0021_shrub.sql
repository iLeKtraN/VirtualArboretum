/*
    0021_shrub.sql
    What a plant that lives for years needs: whether it started as a seed or a sapling, when it last woke from a winter, pods for each of its
    flowerings, and pollen of another genus.
    Source: docs/adr/0037-the-first-shrub.md (S6, S8, V2), docs/spec/phase-3.md (F16, F30 to F35).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. Every plant so far started as a seed, never slept, and flowered at most once.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.plant_start
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_plant_start PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_plant_start_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.plant_start (code, name, sort_order, description) VALUES
    ('seed',    N'Seed',    10, N'It was planted as a seed.'),
    ('sapling', N'Sapling', 20, N'It was planted with its first leaves, where a seedling''s stage ends.');
GO

-- flowering is the cycle in state, for queries that mustn't read all of that: which flowering the plant is in, or comes to next. An annual stays
-- at 1. woke_at is null for a plant that never slept through a winter, or that is asleep.
ALTER TABLE dbo.plant ADD
    start_code  varchar(32)        NOT NULL CONSTRAINT df_plant_start DEFAULT ('seed') CONSTRAINT fk_plant_start FOREIGN KEY REFERENCES dbo.plant_start (code),
    flowering   smallint           NOT NULL CONSTRAINT df_plant_flowering DEFAULT (1) CONSTRAINT ck_plant_flowering CHECK (flowering > 0),
    woke_at     datetimeoffset(3)  NULL     CONSTRAINT ck_plant_woke_at_utc CHECK (DATEPART(TZOFFSET, woke_at) = 0);
GO

-- Which of the plant's flowerings the pollen came in. A plant bears up to four pods in each.
ALTER TABLE dbo.pollination ADD
    flowering smallint NOT NULL CONSTRAINT df_pollination_flowering DEFAULT (1) CONSTRAINT ck_pollination_flowering CHECK (flowering > 0);
GO

DROP INDEX uq_pollination_pod ON dbo.pollination;
CREATE UNIQUE INDEX uq_pollination_pod ON dbo.pollination (plant_id, flowering, pod_number) WHERE pod_number IS NOT NULL;
CREATE INDEX ix_pollination_rejected ON dbo.pollination (plant_id) INCLUDE (way_code, flowering) WHERE pod_number IS NULL WITH (DROP_EXISTING = ON);
GO

-- Without a pod_number, the plant rejected its own pollen, or the pollen was of another genus. Such pollen makes no seeds, so it has no kind.
ALTER TABLE dbo.pollination DROP CONSTRAINT ck_pollination_pod_number, ck_pollination_kind;
GO
ALTER TABLE dbo.pollination ADD
    CONSTRAINT ck_pollination_pod_number CHECK (pod_number IS NULL OR pod_number BETWEEN 1 AND 4),
    CONSTRAINT ck_pollination_kind CHECK (
        IIF(kind_code IS NULL, 0, 1) + IIF(bred_cross_id IS NULL, 0, 1) = IIF(pod_number IS NULL AND pollen_plant_id <> plant_id, 0, 1)),
    CONSTRAINT ck_pollination_other_genus CHECK (way_code = 'by_hand' OR pod_number IS NOT NULL OR pollen_plant_id = plant_id);
GO

COMMIT TRANSACTION;
GO
