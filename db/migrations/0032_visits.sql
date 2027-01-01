/*
    0032_visits.sql
    Open gardens, what their owners have seen, and the notice of a visit. Mends a way for two gardeners to block each other.
    Source: docs/spec/phase-4.md (M14 to M18), docs/adr/0047-gardeners-and-visits.md (1A, 2A, 3B, Y8 to Y11).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. Every garden is closed until its owner opens it.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Lets a visit read a whole garden as it was at one moment without holding a lock, so that nobody waits for a visitor. Nothing else uses it.
-- It can't be part of a transaction, and doing it twice does no harm.
ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON;
GO

BEGIN TRANSACTION;
GO

-- A gardener without a row has a closed garden, and has seen nothing in it yet.
CREATE TABLE dbo.garden_door
(
    gardener_id      bigint             NOT NULL,
    opened_at        datetimeoffset(3)  NULL,  -- null while it is closed
    seen_at          datetimeoffset(3)  NULL,  -- how the garden was when its owner last had it on the screen
    seen_in_dark_at  datetimeoffset(3)  NULL,  -- the same, while it was dark in it

    CONSTRAINT pk_garden_door PRIMARY KEY CLUSTERED (gardener_id),
    CONSTRAINT fk_garden_door_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_garden_door_seen_in_dark_at CHECK (seen_in_dark_at IS NULL OR (seen_at IS NOT NULL AND seen_in_dark_at <= seen_at)),
    CONSTRAINT ck_garden_door_opened_at_utc CHECK (DATEPART(TZOFFSET, opened_at) = 0),
    CONSTRAINT ck_garden_door_seen_at_utc CHECK (DATEPART(TZOFFSET, seen_at) = 0),
    CONSTRAINT ck_garden_door_seen_in_dark_at_utc CHECK (DATEPART(TZOFFSET, seen_in_dark_at) = 0)
);
GO

INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('visits', N'Visits', 70, N'Who came to see your garden. Only you are told.');
GO

INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('garden_visited', N'Visit', 180, N'Another gardener looked at your garden, at most once a day for each.', 'visits', 'info');
GO

-- As in 0015, but it looks its plant up by number. Left to choose, the server read through everybody's plants, and two gardeners who planted
-- outdoors at the same moment could each wait for the other.
ALTER TRIGGER dbo.trg_plant_spot_past ON dbo.plant_spot
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT plant_id, since FROM inserted UNION ALL SELECT plant_id, since FROM deleted) AS changed
        INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = changed.plant_id
        WHERE changed.since < p.state_as_of)
        THROW 51062, 'plant_spot: where a plant was in hours it has lived never changes (ADR 0030).', 1;
END;
GO

COMMIT TRANSACTION;
GO
