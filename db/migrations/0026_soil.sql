/*
    0026_soil.sql
    The soil of each place outdoors, and what each plant got from its garden each day.
    Source: docs/adr/0044-soil-shade-and-seedlings.md, Decisions 1 to 6, 10 and 11.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. Days before this have no row in plant_day, so every life until now stays as it was lived.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- A day starts at midnight by the sun at the gardener's place. Both are null until the garden is first worked out with a place.
ALTER TABLE dbo.garden ADD
    day_started_at  datetimeoffset(3)  NULL CONSTRAINT ck_garden_day_started_at CHECK (DATEPART(TZOFFSET, day_started_at) = 0 AND DATEPART(MINUTE, day_started_at) = 0 AND DATEPART(SECOND, day_started_at) = 0),
    next_day_at     datetimeoffset(3)  NULL CONSTRAINT ck_garden_next_day_at CHECK (DATEPART(TZOFFSET, next_day_at) = 0 AND DATEPART(MINUTE, next_day_at) = 0 AND DATEPART(SECOND, next_day_at) = 0);
GO

-- To find quickly which gardens have a day to begin.
CREATE INDEX ix_garden_next_day ON dbo.garden (next_day_at) WHERE next_day_at IS NOT NULL;
GO

-- While a living plant stands in a place, its own water meter is the moisture there and counts instead of this one.
CREATE TABLE dbo.garden_soil
(
    gardener_id   bigint             NOT NULL,
    place_code    varchar(32)        NOT NULL,
    moisture      decimal(9,6)       NOT NULL,  -- as a plant's water meter: 1 is full, and a little more is too wet
    moisture_at   datetimeoffset(3)  NOT NULL,  -- up to when that is worked out
    food          decimal(9,6)       NOT NULL,  -- in full food meters of a plant
    leaves        decimal(9,6)       NOT NULL,  -- fallen ones, as the food that they turn into
    drying_share  decimal(7,6)       NOT NULL,  -- how fast the place dries today, against one without shade, leaves and roots
    CONSTRAINT pk_garden_soil PRIMARY KEY CLUSTERED (gardener_id, place_code),
    CONSTRAINT fk_garden_soil_garden FOREIGN KEY (gardener_id) REFERENCES dbo.garden (gardener_id),
    CONSTRAINT fk_garden_soil_place FOREIGN KEY (place_code) REFERENCES dbo.garden_place (code),
    CONSTRAINT ck_garden_soil_amounts CHECK (moisture >= 0 AND food >= 0 AND leaves >= 0 AND drying_share BETWEEN 0 AND 1),
    CONSTRAINT ck_garden_soil_moisture_at CHECK (DATEPART(TZOFFSET, moisture_at) = 0 AND DATEPART(MINUTE, moisture_at) = 0 AND DATEPART(SECOND, moisture_at) = 0)
);
GO

-- With these rows a plant can live its life again alone, whatever stood around it.
CREATE TABLE dbo.plant_day
(
    plant_id              bigint             NOT NULL,
    since                 datetimeoffset(3)  NOT NULL,  -- when the day started
    drying_share          decimal(7,6)       NOT NULL,  -- how fast its place dried
    food                  decimal(9,6)       NOT NULL,  -- what the soil gave it
    water                 decimal(9,6)       NOT NULL,  -- what its neighbours gave it, or below 0 what it gave them
    biological_age_s      bigint             NOT NULL,  -- how old it was then, by which the next day tells how much food it took
    food_kept             decimal(9,6)       NOT NULL,  -- food it took outdoors and hasn't given back yet
    garden_rules_version  smallint           NOT NULL,
    CONSTRAINT pk_plant_day PRIMARY KEY CLUSTERED (plant_id, since),
    CONSTRAINT fk_plant_day_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_plant_day_since CHECK (DATEPART(TZOFFSET, since) = 0 AND DATEPART(MINUTE, since) = 0 AND DATEPART(SECOND, since) = 0),
    CONSTRAINT ck_plant_day_amounts CHECK (drying_share BETWEEN 0 AND 1 AND food BETWEEN 0 AND 1 AND water BETWEEN -1 AND 1 AND biological_age_s >= 0 AND food_kept >= 0)
);
GO

CREATE TRIGGER dbo.trg_plant_day_immutable ON dbo.plant_day
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51063, 'plant_day rows are immutable: what a plant got on a day it has lived never changes (ADR 0044).', 1;
END;
GO
