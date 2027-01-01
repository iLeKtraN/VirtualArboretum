/*
    0037_living_park.sql
    A garden in a region that nobody owns, and who watered it.
    Source: docs/spec/phase-4.md (M37 to M39), docs/adr/0050-the-living-park.md.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. A park has a row in dbo.gardener, like every garden, but no account: nobody can sign in to it, and nobody
    is told anything for it. The procedure that removes a garden learns of the new table.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Four beds of eight. The numbers sort like the places, and in each bed they are as in a garden.
INSERT dbo.garden_place (code, name, sort_order, description, spot_code) VALUES
    ('park_1_1', N'Park bed 1, place 1', 130, N'The first from the left in the back row of the first bed in a living park.', 'outdoors'),
    ('park_1_2', N'Park bed 1, place 2', 140, N'The second from the left in the back row of the first bed in a living park.', 'outdoors'),
    ('park_1_3', N'Park bed 1, place 3', 150, N'The third from the left in the back row of the first bed in a living park.', 'outdoors'),
    ('park_1_4', N'Park bed 1, place 4', 160, N'The fourth from the left in the back row of the first bed in a living park.', 'outdoors'),
    ('park_1_5', N'Park bed 1, place 5', 170, N'The first from the left in the front row of the first bed in a living park.', 'outdoors'),
    ('park_1_6', N'Park bed 1, place 6', 180, N'The second from the left in the front row of the first bed in a living park.', 'outdoors'),
    ('park_1_7', N'Park bed 1, place 7', 190, N'The third from the left in the front row of the first bed in a living park.', 'outdoors'),
    ('park_1_8', N'Park bed 1, place 8', 200, N'The fourth from the left in the front row of the first bed in a living park.', 'outdoors'),
    ('park_2_1', N'Park bed 2, place 1', 210, N'The first from the left in the back row of the second bed in a living park.', 'outdoors'),
    ('park_2_2', N'Park bed 2, place 2', 220, N'The second from the left in the back row of the second bed in a living park.', 'outdoors'),
    ('park_2_3', N'Park bed 2, place 3', 230, N'The third from the left in the back row of the second bed in a living park.', 'outdoors'),
    ('park_2_4', N'Park bed 2, place 4', 240, N'The fourth from the left in the back row of the second bed in a living park.', 'outdoors'),
    ('park_2_5', N'Park bed 2, place 5', 250, N'The first from the left in the front row of the second bed in a living park.', 'outdoors'),
    ('park_2_6', N'Park bed 2, place 6', 260, N'The second from the left in the front row of the second bed in a living park.', 'outdoors'),
    ('park_2_7', N'Park bed 2, place 7', 270, N'The third from the left in the front row of the second bed in a living park.', 'outdoors'),
    ('park_2_8', N'Park bed 2, place 8', 280, N'The fourth from the left in the front row of the second bed in a living park.', 'outdoors'),
    ('park_3_1', N'Park bed 3, place 1', 290, N'The first from the left in the back row of the third bed in a living park.', 'outdoors'),
    ('park_3_2', N'Park bed 3, place 2', 300, N'The second from the left in the back row of the third bed in a living park.', 'outdoors'),
    ('park_3_3', N'Park bed 3, place 3', 310, N'The third from the left in the back row of the third bed in a living park.', 'outdoors'),
    ('park_3_4', N'Park bed 3, place 4', 320, N'The fourth from the left in the back row of the third bed in a living park.', 'outdoors'),
    ('park_3_5', N'Park bed 3, place 5', 330, N'The first from the left in the front row of the third bed in a living park.', 'outdoors'),
    ('park_3_6', N'Park bed 3, place 6', 340, N'The second from the left in the front row of the third bed in a living park.', 'outdoors'),
    ('park_3_7', N'Park bed 3, place 7', 350, N'The third from the left in the front row of the third bed in a living park.', 'outdoors'),
    ('park_3_8', N'Park bed 3, place 8', 360, N'The fourth from the left in the front row of the third bed in a living park.', 'outdoors'),
    ('park_4_1', N'Park bed 4, place 1', 370, N'The first from the left in the back row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_2', N'Park bed 4, place 2', 380, N'The second from the left in the back row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_3', N'Park bed 4, place 3', 390, N'The third from the left in the back row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_4', N'Park bed 4, place 4', 400, N'The fourth from the left in the back row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_5', N'Park bed 4, place 5', 410, N'The first from the left in the front row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_6', N'Park bed 4, place 6', 420, N'The second from the left in the front row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_7', N'Park bed 4, place 7', 430, N'The third from the left in the front row of the fourth bed in a living park.', 'outdoors'),
    ('park_4_8', N'Park bed 4, place 8', 440, N'The fourth from the left in the front row of the fourth bed in a living park.', 'outdoors');
GO

CREATE TABLE dbo.park
(
    region_code  char(15)           NOT NULL,  -- an H3 cell of size 3, about 120 km across
    region_name  nvarchar(100)      NOT NULL,  -- as it was called then
    gardener_id  bigint             NOT NULL,  -- the garden that it is. Its zone is the hexagon in the middle of the region
    begun_at     datetimeoffset(3)  NOT NULL,
    dry_told_at  datetimeoffset(3)  NULL,      -- when the region's gardeners last heard that it is dry

    CONSTRAINT pk_park PRIMARY KEY CLUSTERED (region_code),
    CONSTRAINT uq_park_gardener UNIQUE (gardener_id),
    CONSTRAINT fk_park_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_park_begun_at_utc CHECK (DATEPART(TZOFFSET, begun_at) = 0),
    CONSTRAINT ck_park_dry_told_at_utc CHECK (DATEPART(TZOFFSET, dry_told_at) = 0)
);
GO

-- Somebody watered a bed. What it did to the plants is in dbo.care_event. What the stream does is only there.
CREATE TABLE dbo.park_watering
(
    park_watering_id   bigint             NOT NULL IDENTITY(1, 1),
    region_code        char(15)           NOT NULL,
    bed_number         tinyint            NOT NULL,
    gardener_id        bigint             NULL,      -- null once they have left
    watered_at         datetimeoffset(3)  NOT NULL,
    client_request_id  uniqueidentifier   NOT NULL,

    CONSTRAINT pk_park_watering PRIMARY KEY CLUSTERED (park_watering_id),
    CONSTRAINT uq_park_watering_request UNIQUE (region_code, client_request_id),
    CONSTRAINT fk_park_watering_park FOREIGN KEY (region_code) REFERENCES dbo.park (region_code),
    CONSTRAINT fk_park_watering_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_park_watering_bed CHECK (bed_number BETWEEN 1 AND 4),
    CONSTRAINT ck_park_watering_watered_at_utc CHECK (DATEPART(TZOFFSET, watered_at) = 0)
);
GO

CREATE INDEX ix_park_watering_gardener ON dbo.park_watering (gardener_id) WHERE gardener_id IS NOT NULL;
GO

INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('park_dry', N'Dry park', 230, N'A bed in the living park of your region is dry. At most once in two weeks.', 'wild', 'info');
GO

-- As in 0036, and with who watered.
ALTER PROCEDURE dbo.remove_gardener
    @public_id uniqueidentifier,
    @now datetimeoffset(3)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET DEADLOCK_PRIORITY LOW;  -- it can be tried again, and nobody waits for it
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @gardener_id bigint, @is_keeper bit, @leaving_since datetimeoffset(3);
        SELECT @gardener_id = gardener_id, @is_keeper = is_keeper, @leaving_since = leaving_since
        FROM dbo.account WITH (UPDLOCK, HOLDLOCK) WHERE public_id = @public_id;
        IF @gardener_id IS NULL
            THROW 51070, 'There is no such gardener.', 1;
        IF @is_keeper = 1
            THROW 51071, 'The keeper''s garden is never removed (ADR 0047).', 1;
        IF @leaving_since IS NULL OR @leaving_since > DATEADD(DAY, -7, @now)
            THROW 51072, 'This gardener isn''t leaving, or not for seven days yet (ADR 0047).', 1;

        EXEC sys.sp_set_session_context @key = N'removed_gardener', @value = @gardener_id;

        -- The garden before its plants, as everywhere.
        DECLARE @lock bigint = (SELECT gardener_id FROM dbo.garden WITH (UPDLOCK) WHERE gardener_id = @gardener_id);
        DECLARE @plants TABLE (plant_id bigint NOT NULL PRIMARY KEY);
        INSERT @plants SELECT plant_id FROM dbo.plant WITH (UPDLOCK, FORCESEEK(ix_plant_gardener (gardener_id))) WHERE gardener_id = @gardener_id;
        DECLARE @pollinations TABLE (pollination_id bigint NOT NULL PRIMARY KEY);
        INSERT @pollinations SELECT o.pollination_id FROM dbo.pollination AS o JOIN @plants AS p ON p.plant_id = o.plant_id;

        -- What others may have too, to look at once the rest is gone.
        DECLARE @zones TABLE (code char(15) NOT NULL PRIMARY KEY);
        INSERT @zones
        SELECT zone_code FROM dbo.gardener WHERE gardener_id = @gardener_id AND zone_code IS NOT NULL
        UNION SELECT s.zone_code FROM dbo.plant_spot AS s JOIN @plants AS p ON p.plant_id = s.plant_id WHERE s.zone_code IS NOT NULL;
        DECLARE @genomes TABLE (genome_id bigint NOT NULL PRIMARY KEY);
        INSERT @genomes
        SELECT l.genome_id FROM dbo.plant AS l JOIN @plants AS p ON p.plant_id = l.plant_id
        UNION SELECT s.genome_id FROM dbo.plant_sport AS s JOIN @plants AS p ON p.plant_id = s.plant_id
        UNION SELECT b.genome_id FROM dbo.bred_seed AS b JOIN @pollinations AS o ON o.pollination_id = b.pollination_id
        UNION SELECT genome_id FROM dbo.wild_find WHERE gardener_id = @gardener_id
        UNION SELECT s.genome_id FROM dbo.given_seed AS s JOIN dbo.seed_gift AS t ON t.seed_gift_id = s.seed_gift_id WHERE t.gardener_id = @gardener_id;

        -- Notices: their own, and those that tell others of their visits, gifts, flowers and news.
        DECLARE @notices TABLE (notice_id bigint NOT NULL PRIMARY KEY);
        INSERT @notices
        SELECT notice_id FROM dbo.notice
        WHERE gardener_id = @gardener_id
           OR (kind_code = 'garden_visited' AND dedupe_key LIKE 'garden_visited:' + LOWER(CONVERT(char(36), @public_id)) + ':%')
           OR (kind_code = 'seed_given' AND dedupe_key LIKE 'seed_given:' + LOWER(CONVERT(char(36), @public_id)) + ':%')
           OR (kind_code = 'flower_shown' AND dedupe_key LIKE 'flower_shown:' + LOWER(CONVERT(char(36), @public_id)) + ':%')
           OR (kind_code = 'garden_news' AND dedupe_key LIKE 'garden_news:' + LOWER(CONVERT(char(36), @public_id)) + ':%')
           OR (kind_code = 'garden_followed' AND dedupe_key = 'garden_followed:' + LOWER(CONVERT(char(36), @public_id)));
        DELETE f FROM dbo.shown_flower AS f JOIN @plants AS p ON p.plant_id = f.plant_id;
        UPDATE f SET notice_id = NULL FROM dbo.shown_flower AS f JOIN @notices AS n ON n.notice_id = f.notice_id;
        DELETE d FROM dbo.notice_delivery AS d JOIN @notices AS n ON n.notice_id = d.notice_id;
        DELETE n FROM dbo.notice AS n JOIN @notices AS gone ON gone.notice_id = n.notice_id;
        DELETE dbo.notice_subscription WHERE gardener_id = @gardener_id;
        DELETE dbo.push_subscription WHERE gardener_id = @gardener_id;
        DELETE dbo.gardener_email WHERE gardener_id = @gardener_id;

        -- What they wrote, did and guessed, and how their plants lived.
        DELETE t FROM dbo.plant_note AS t JOIN @plants AS p ON p.plant_id = t.plant_id;
        DELETE t FROM dbo.plant_guess AS t JOIN @plants AS p ON p.plant_id = t.plant_id;
        DELETE t FROM dbo.care_event AS t JOIN @plants AS p ON p.plant_id = t.plant_id;
        DELETE t FROM dbo.plant_event AS t JOIN @plants AS p ON p.plant_id = t.plant_id;
        DELETE t FROM dbo.plant_day AS t JOIN @plants AS p ON p.plant_id = t.plant_id;
        DELETE t FROM dbo.plant_spot AS t JOIN @plants AS p ON p.plant_id = t.plant_id;
        DELETE dbo.sighting_note WHERE gardener_id = @gardener_id;
        UPDATE dbo.park_watering SET gardener_id = NULL WHERE gardener_id = @gardener_id;  -- the park was watered all the same

        -- What they gave stays with whoever has it, without their name and without what they called their plants (ADR 0048, G10).
        UPDATE dbo.seed_gift
        SET seed_parent = IIF(bred_by_id = @gardener_id, JSON_MODIFY(seed_parent, '$.name', NULL), seed_parent),
            pollen_parent = IIF(bred_by_id = @gardener_id, JSON_MODIFY(pollen_parent, '$.name', NULL), pollen_parent),
            giver_id = NULLIF(giver_id, @gardener_id),
            bred_by_id = NULLIF(bred_by_id, @gardener_id)
        WHERE gardener_id <> @gardener_id AND (giver_id = @gardener_id OR bred_by_id = @gardener_id);
        UPDATE dbo.bred_cross SET named_by_id = NULL WHERE named_by_id = @gardener_id;
        UPDATE dbo.variety SET named_by_id = NULL WHERE named_by_id = @gardener_id;

        -- Seeds, pods and plants, which point to each other.
        DELETE s FROM dbo.given_seed AS s JOIN dbo.seed_gift AS t ON t.seed_gift_id = s.seed_gift_id WHERE t.gardener_id = @gardener_id;
        DELETE dbo.ground_seed WHERE gardener_id = @gardener_id;
        DELETE dbo.taken_seed WHERE gardener_id = @gardener_id;
        DELETE b FROM dbo.bred_seed AS b JOIN @pollinations AS o ON o.pollination_id = b.pollination_id;
        UPDATE l SET pollination_id = NULL FROM dbo.plant AS l JOIN @plants AS p ON p.plant_id = l.plant_id WHERE l.pollination_id IS NOT NULL;
        DELETE x FROM dbo.outside_pollen AS x JOIN @pollinations AS gone ON gone.pollination_id = x.pollination_id;
        DELETE o FROM dbo.pollination AS o JOIN @pollinations AS gone ON gone.pollination_id = o.pollination_id;
        DELETE s FROM dbo.plant_sport AS s JOIN @plants AS p ON p.plant_id = s.plant_id;
        DELETE l FROM dbo.plant AS l JOIN @plants AS p ON p.plant_id = l.plant_id;
        DELETE dbo.wild_find WHERE gardener_id = @gardener_id;
        DELETE dbo.seed_gift WHERE gardener_id = @gardener_id;
        DELETE dbo.variety WHERE gardener_id = @gardener_id;
        DELETE dbo.bred_cross WHERE gardener_id = @gardener_id;

        -- The garden, and the weather of its place if nobody else lives there.
        DELETE dbo.seen_kind WHERE gardener_id = @gardener_id;
        DELETE dbo.garden_soil WHERE gardener_id = @gardener_id;
        DELETE dbo.garden WHERE gardener_id = @gardener_id;
        DELETE dbo.garden_follow WHERE follower_id = @gardener_id;
        DELETE dbo.garden_follow WHERE owner_id = @gardener_id;
        DELETE dbo.garden_door WHERE gardener_id = @gardener_id;
        UPDATE dbo.gardener SET zone_code = NULL WHERE gardener_id = @gardener_id;
        DELETE z FROM @zones AS z
        WHERE EXISTS (SELECT 1 FROM dbo.gardener AS g WHERE g.zone_code = z.code) OR EXISTS (SELECT 1 FROM dbo.plant_spot AS s WHERE s.zone_code = z.code);
        DELETE w FROM dbo.weather_hour AS w JOIN @zones AS z ON z.code = w.zone_code;
        DELETE c FROM dbo.zone_climate AS c JOIN @zones AS z ON z.code = c.zone_code;
        DELETE p FROM dbo.zone AS p JOIN @zones AS z ON z.code = p.code;

        DELETE g FROM dbo.genome AS g JOIN @genomes AS own ON own.genome_id = g.genome_id
        WHERE NOT EXISTS (SELECT 1 FROM dbo.plant AS l WHERE l.genome_id = g.genome_id)
          AND NOT EXISTS (SELECT 1 FROM dbo.plant_sport AS s WHERE s.genome_id = g.genome_id)
          AND NOT EXISTS (SELECT 1 FROM dbo.bred_seed AS b WHERE b.genome_id = g.genome_id)
          AND NOT EXISTS (SELECT 1 FROM dbo.wild_find AS f WHERE f.genome_id = g.genome_id)
          AND NOT EXISTS (SELECT 1 FROM dbo.given_seed AS s WHERE s.genome_id = g.genome_id)
          AND NOT EXISTS (SELECT 1 FROM dbo.founder AS f WHERE f.genome_id = g.genome_id);

        -- Last, because the triggers ask it who is leaving.
        DELETE dbo.invitation WHERE gardener_id = @gardener_id;
        DELETE dbo.account WHERE gardener_id = @gardener_id;
        DELETE dbo.gardener WHERE gardener_id = @gardener_id;

        COMMIT TRANSACTION;
        EXEC sys.sp_set_session_context @key = N'removed_gardener', @value = NULL;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        EXEC sys.sp_set_session_context @key = N'removed_gardener', @value = NULL;
        THROW;
    END CATCH;
END;
GO

COMMIT TRANSACTION;
GO
