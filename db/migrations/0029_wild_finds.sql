/*
    0029_wild_finds.sql
    Seeds that a gardener took home from the wild, and which plant came from which.
    Source: docs/spec/phase-4.md (M4 to M10), docs/adr/0046-the-wild.md.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. The wild plants themselves are never stored: they follow from the region and the week.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.wild_find
(
    wild_find_id  bigint             NOT NULL IDENTITY(1, 1),
    public_id     uniqueidentifier   NOT NULL CONSTRAINT df_wild_find_public_id DEFAULT (NEWID()),
    gardener_id   bigint             NOT NULL,
    week_start    date               NOT NULL,  -- the Monday on which the region's week began
    region_code   char(15)           NOT NULL,  -- an H3 cell of size 3, about 120 km across
    region_name   nvarchar(100)      NOT NULL,  -- as it was called then, and so for the park
    plant_number  smallint           NOT NULL,  -- which of that week's wild plants
    park_id       varchar(32)        NULL,      -- null in the open country
    park_name     nvarchar(200)      NULL,
    kind_code     varchar(32)        NOT NULL,
    genome_id     bigint             NOT NULL,  -- the seed's own, not the wild plant's
    found_at      datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_wild_find PRIMARY KEY CLUSTERED (wild_find_id),
    CONSTRAINT uq_wild_find_public_id UNIQUE (public_id),
    CONSTRAINT uq_wild_find_plant UNIQUE (gardener_id, week_start, region_code, plant_number),
    CONSTRAINT fk_wild_find_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_wild_find_kind FOREIGN KEY (kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_wild_find_genome FOREIGN KEY (genome_id) REFERENCES dbo.genome (genome_id),
    CONSTRAINT ck_wild_find_week_start CHECK (DATEDIFF(DAY, '19000101', week_start) % 7 = 0),  -- 1 January 1900 was a Monday
    CONSTRAINT ck_wild_find_plant_number CHECK (plant_number > 0),
    CONSTRAINT ck_wild_find_park CHECK ((park_id IS NULL AND park_name IS NULL) OR (park_id IS NOT NULL AND park_name IS NOT NULL)),
    CONSTRAINT ck_wild_find_found_at_utc CHECK (DATEPART(TZOFFSET, found_at) = 0)
);
GO

-- A find is in the drawer until a plant has it.
ALTER TABLE dbo.plant ADD
    wild_find_id bigint NULL CONSTRAINT fk_plant_wild_find FOREIGN KEY REFERENCES dbo.wild_find (wild_find_id);
GO

ALTER TABLE dbo.plant ADD CONSTRAINT ck_plant_one_source CHECK (wild_find_id IS NULL OR pollination_id IS NULL);
CREATE UNIQUE INDEX uq_plant_wild_find ON dbo.plant (wild_find_id) WHERE wild_find_id IS NOT NULL;
GO

COMMIT TRANSACTION;
GO
