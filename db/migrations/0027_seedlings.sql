/*
    0027_seedlings.sql
    Seeds on the ground, plants that came up by themselves, dead ones that rotted away, and where seeds may come up.
    Source: docs/adr/0044-soil-shade-and-seedlings.md, Decisions 7 to 9.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. Seeds may come up in every place outdoors until the gardener says otherwise.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- A seed that fell outdoors when its plant was cleared or had rotted. Once it came up or was picked up, bred_seed has it too. One that rotted
-- is only here.
CREATE TABLE dbo.ground_seed
(
    pollination_id  bigint             NOT NULL,
    seed_number     tinyint            NOT NULL,  -- which of the three in the pod
    gardener_id     bigint             NOT NULL,
    fell_at         datetimeoffset(3)  NOT NULL,
    gone_at         datetimeoffset(3)  NULL,      -- null while it lies there

    CONSTRAINT pk_ground_seed PRIMARY KEY CLUSTERED (pollination_id, seed_number),
    CONSTRAINT fk_ground_seed_pollination FOREIGN KEY (pollination_id) REFERENCES dbo.pollination (pollination_id),
    CONSTRAINT fk_ground_seed_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_ground_seed_number CHECK (seed_number BETWEEN 1 AND 3),
    CONSTRAINT ck_ground_seed_fell_at_utc CHECK (DATEPART(TZOFFSET, fell_at) = 0),
    CONSTRAINT ck_ground_seed_gone_at CHECK (DATEPART(TZOFFSET, gone_at) = 0 AND gone_at >= fell_at)
);
GO

CREATE INDEX ix_ground_seed_garden ON dbo.ground_seed (gardener_id, fell_at) WHERE gone_at IS NULL;
GO

ALTER TABLE dbo.plant ADD
    -- The water it started with, if it came up by itself. Null for every plant that the gardener planted, who waters it then (ADR 0044, E4).
    start_moisture  decimal(9,6)  NULL CONSTRAINT ck_plant_start_moisture CHECK (start_moisture >= 0),
    -- Whether it went away by itself. cleared_at says when.
    has_rotted      bit           NOT NULL CONSTRAINT df_plant_has_rotted DEFAULT (0);
GO

-- Whether seeds may come up there when it is free (Decision 8).
ALTER TABLE dbo.garden_soil ADD
    seeds_come_up bit NOT NULL CONSTRAINT df_garden_soil_seeds_come_up DEFAULT (1);
GO

COMMIT TRANSACTION;
GO
