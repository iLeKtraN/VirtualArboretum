/*
    0017_garden.sql
    Twelve places in the garden, one plant in each, and when a plant was cleared from its place.
    Source: docs/spec/phase-3.md (F1 to F8), docs/adr/0035-places-and-herbarium.md.
    Target: SQL Server 2025. Forward-only.

    Each gardener's newest plant, the one the page shows, gets the first place in the spot it is in, alive or dead. Every older one was
    cleared when the next was planted. Nothing about how a plant lives is changed.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Everyone has the same twelve.
CREATE TABLE dbo.garden_place
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    spot_code    varchar(32)    NOT NULL,
    CONSTRAINT pk_garden_place PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_garden_place_sort_order UNIQUE (sort_order),
    CONSTRAINT fk_garden_place_spot FOREIGN KEY (spot_code) REFERENCES dbo.spot (code)
);
GO
INSERT dbo.garden_place (code, name, sort_order, description, spot_code) VALUES
    ('greenhouse_1', N'Greenhouse 1',  10, N'The first from the left in the greenhouse.',       'greenhouse'),
    ('greenhouse_2', N'Greenhouse 2',  20, N'The second from the left in the greenhouse.',      'greenhouse'),
    ('greenhouse_3', N'Greenhouse 3',  30, N'The third from the left in the greenhouse.',       'greenhouse'),
    ('greenhouse_4', N'Greenhouse 4',  40, N'The fourth from the left in the greenhouse.',      'greenhouse'),
    ('outdoors_1',   N'Outdoors 1',    50, N'The first from the left in the back row outdoors.',   'outdoors'),
    ('outdoors_2',   N'Outdoors 2',    60, N'The second from the left in the back row outdoors.',  'outdoors'),
    ('outdoors_3',   N'Outdoors 3',    70, N'The third from the left in the back row outdoors.',   'outdoors'),
    ('outdoors_4',   N'Outdoors 4',    80, N'The fourth from the left in the back row outdoors.',  'outdoors'),
    ('outdoors_5',   N'Outdoors 5',    90, N'The first from the left in the front row outdoors.',  'outdoors'),
    ('outdoors_6',   N'Outdoors 6',   100, N'The second from the left in the front row outdoors.', 'outdoors'),
    ('outdoors_7',   N'Outdoors 7',   110, N'The third from the left in the front row outdoors.',  'outdoors'),
    ('outdoors_8',   N'Outdoors 8',   120, N'The fourth from the left in the front row outdoors.', 'outdoors');
GO

-- place_code is where a plant stands now; plant_spot keeps where it has been. A living plant that was cleared stays alive in this row,
-- as it was at that moment, and lives no further.
ALTER TABLE dbo.plant ADD
    place_code  varchar(32)        NULL CONSTRAINT fk_plant_garden_place FOREIGN KEY REFERENCES dbo.garden_place (code),
    cleared_at  datetimeoffset(3)  NULL;
GO

WITH ordered AS
(
    SELECT p.place_code, p.cleared_at, spot.code AS spot_code,
           LEAD(p.created_at) OVER (PARTITION BY p.gardener_id ORDER BY p.plant_id) AS replaced_at
    FROM dbo.plant AS p
    OUTER APPLY (SELECT TOP (1) s.spot_code AS code FROM dbo.plant_spot AS s WHERE s.plant_id = p.plant_id ORDER BY s.since DESC) AS spot
)
UPDATE ordered
SET cleared_at = replaced_at,
    place_code = CASE WHEN replaced_at IS NULL THEN ISNULL(spot_code, 'greenhouse') + '_1' END;
GO

ALTER TABLE dbo.plant ADD
    CONSTRAINT ck_plant_place_or_cleared CHECK ((place_code IS NULL AND cleared_at IS NOT NULL) OR (place_code IS NOT NULL AND cleared_at IS NULL)),
    CONSTRAINT ck_plant_cleared_at_utc CHECK (cleared_at IS NULL OR DATEPART(TZOFFSET, cleared_at) = 0);
GO

CREATE UNIQUE INDEX uq_plant_place ON dbo.plant (gardener_id, place_code) WHERE place_code IS NOT NULL;
GO

COMMIT TRANSACTION;
GO
