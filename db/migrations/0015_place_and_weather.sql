/*
    0015_place_and_weather.sql
    Places on the map as hexagons with their climate, the weather of the hours that have passed, and where each plant was and since when.
    Source: docs/adr/0029-seasons-rain-and-place.md, docs/spec/phase-2.md (part 1), docs/adr/0030-place-and-weather-in-the-database.md.
    Target: SQL Server 2025. Forward-only.

    A plant without a row in plant_spot is in the greenhouse, so every plant from before this script lives on unchanged.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

/* ---------------------------------------------------------------- lookups */
CREATE TABLE dbo.spot
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_spot PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_spot_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.spot (code, name, sort_order, description) VALUES
    ('greenhouse', N'Greenhouse', 10, N'The same every day: 12 hours of light, no rain and no frost.'),
    ('outdoors',   N'Outdoors',   20, N'The real sun and the weather of the gardener''s hexagon.');
GO

CREATE TABLE dbo.weather_source
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_weather_source PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_weather_source_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.weather_source (code, name, sort_order, description) VALUES
    ('made_up',    N'Made up',    10, N'Worked out from the climate of the hexagon, because no real weather was known.'),
    ('open_meteo', N'Open-Meteo', 20, N'Real weather from open-meteo.com.');
GO

/* ---------------------------------------------------------------- places */
-- Only the number of the hexagon (H3, size 4): no coordinates, and nothing about who is there.
CREATE TABLE dbo.zone
(
    code        char(15)           NOT NULL,
    created_at  datetimeoffset(3)  NOT NULL CONSTRAINT df_zone_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    CONSTRAINT pk_zone PRIMARY KEY CLUSTERED (code),
    CONSTRAINT ck_zone_code CHECK (code COLLATE Latin1_General_BIN2 LIKE '84' + REPLICATE('[0-9a-f]', 13)),
    CONSTRAINT ck_zone_created_at_utc CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO

-- What is usual there. Made-up weather and the growing season come from it, so it never changes.
CREATE TABLE dbo.zone_climate
(
    zone_code          char(15)      NOT NULL,
    month              tinyint       NOT NULL,
    day_temperature    decimal(4,1)  NOT NULL,  -- the average of each day's highest, in degrees Celsius
    night_temperature  decimal(4,1)  NOT NULL,  -- the average of each day's lowest
    rain_mm            decimal(6,1)  NOT NULL,  -- in the whole month
    wet_days           decimal(3,1)  NOT NULL,  -- days with 1 mm or more
    CONSTRAINT pk_zone_climate PRIMARY KEY CLUSTERED (zone_code, month),
    CONSTRAINT fk_zone_climate_zone FOREIGN KEY (zone_code) REFERENCES dbo.zone (code),
    CONSTRAINT ck_zone_climate_month CHECK (month BETWEEN 1 AND 12),
    CONSTRAINT ck_zone_climate_temperature CHECK (day_temperature >= night_temperature),
    CONSTRAINT ck_zone_climate_rain CHECK (rain_mm >= 0 AND wet_days BETWEEN 0 AND 31)
);
GO

CREATE TRIGGER dbo.trg_zone_climate_immutable ON dbo.zone_climate
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51060, 'zone_climate rows are immutable (ADR 0030).', 1;
END;
GO

ALTER TABLE dbo.gardener ADD
    zone_code char(15) NULL CONSTRAINT fk_gardener_zone FOREIGN KEY REFERENCES dbo.zone (code);
GO

/* ---------------------------------------------------------------- weather */
-- Hours that a plant has lived through. Coming hours are not here, because they can still change.
CREATE TABLE dbo.weather_hour
(
    zone_code     char(15)           NOT NULL,
    starts_at     datetimeoffset(0)  NOT NULL,
    temperature   decimal(4,1)       NOT NULL,  -- degrees Celsius
    rain_mm       decimal(5,2)       NOT NULL,
    drying_mm     decimal(4,2)       NOT NULL,  -- FAO reference evapotranspiration
    source_code   varchar(32)        NOT NULL,
    CONSTRAINT pk_weather_hour PRIMARY KEY CLUSTERED (zone_code, starts_at),
    CONSTRAINT fk_weather_hour_zone FOREIGN KEY (zone_code) REFERENCES dbo.zone (code),
    CONSTRAINT fk_weather_hour_source FOREIGN KEY (source_code) REFERENCES dbo.weather_source (code),
    CONSTRAINT ck_weather_hour_starts_at CHECK (DATEPART(TZOFFSET, starts_at) = 0 AND DATEPART(MINUTE, starts_at) = 0 AND DATEPART(SECOND, starts_at) = 0),
    CONSTRAINT ck_weather_hour_amounts CHECK (rain_mm >= 0 AND drying_mm >= 0)
);
GO

CREATE TRIGGER dbo.trg_weather_hour_immutable ON dbo.weather_hour
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51061, 'weather_hour rows are immutable: weather that has passed never changes (ADR 0030).', 1;
END;
GO

/* ---------------------------------------------------------------- plants */
-- A plant is in the spot of its newest row. Without a row it is in the greenhouse, and so it was before its first one.
CREATE TABLE dbo.plant_spot
(
    plant_id   bigint             NOT NULL,
    since      datetimeoffset(3)  NOT NULL,  -- the start of the hour from which it counts
    spot_code  varchar(32)        NOT NULL,
    zone_code  char(15)           NULL,      -- outdoors only
    moved_at   datetimeoffset(3)  NOT NULL,  -- when the gardener did it
    CONSTRAINT pk_plant_spot PRIMARY KEY CLUSTERED (plant_id, since),
    CONSTRAINT fk_plant_spot_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_plant_spot_spot FOREIGN KEY (spot_code) REFERENCES dbo.spot (code),
    CONSTRAINT fk_plant_spot_zone FOREIGN KEY (zone_code) REFERENCES dbo.zone (code),
    CONSTRAINT ck_plant_spot_zone CHECK ((spot_code = 'outdoors' AND zone_code IS NOT NULL) OR (spot_code <> 'outdoors' AND zone_code IS NULL)),
    CONSTRAINT ck_plant_spot_since CHECK (DATEPART(TZOFFSET, since) = 0 AND DATEPART(MINUTE, since) = 0 AND DATEPART(SECOND, since) = 0),
    CONSTRAINT ck_plant_spot_moved_at_utc CHECK (DATEPART(TZOFFSET, moved_at) = 0)
);
GO

-- A second move within the hour takes the first one's place, but hours already lived stay as they were.
CREATE TRIGGER dbo.trg_plant_spot_past ON dbo.plant_spot
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT plant_id, since FROM inserted UNION ALL SELECT plant_id, since FROM deleted) AS changed
        JOIN dbo.plant AS p ON p.plant_id = changed.plant_id
        WHERE changed.since < p.state_as_of)
        THROW 51062, 'plant_spot: where a plant was in hours it has lived never changes (ADR 0030).', 1;
END;
GO

-- Hours a seed has rested out of season. They are no part of its life (ADR 0030).
ALTER TABLE dbo.plant ADD
    rested_hours int NOT NULL CONSTRAINT df_plant_rested_hours DEFAULT (0)
        CONSTRAINT ck_plant_rested_hours CHECK (rested_hours >= 0);
GO

/* ---------------------------------------------------------------- notices */
INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('frost_coming', N'Frost is coming', 140, N'Frost is expected within two days where the plant is outdoors.', 'care', 'important');
GO

COMMIT TRANSACTION;
GO
