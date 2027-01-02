/*
    0040_names_in_parks.sql
    The crosses of a zone's living parks: who identified each first, and what it is called there.
    Source: docs/spec/phase-4.md (M40, M41), docs/adr/0053-names-and-polls.md.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. The program gives the crosses that the parks have already their row here when it next looks after them.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- One row for all seven parks of a zone. Each park has a row of its own in dbo.bred_cross besides, which copies the name.
CREATE TABLE dbo.zone_cross
(
    zone_cross_id      bigint             NOT NULL IDENTITY(1, 1),
    public_id          uniqueidentifier   NOT NULL CONSTRAINT df_zone_cross_public_id DEFAULT (NEWID()),
    region_zone_code   char(15)           NOT NULL,
    lower_parent       varchar(32)        NOT NULL,  -- as in dbo.bred_cross: the code of a kind, or # and the zone_cross_id of a cross
    higher_parent      varchar(32)        NOT NULL,
    made_up_name       nvarchar(40)       NOT NULL,
    name               nvarchar(40)       NOT NULL,  -- the made-up one until its finder gives it another
    identified_at      datetimeoffset(3)  NULL,
    found_in           char(15)           NULL,      -- the region in whose park that was
    finder_id          bigint             NULL,      -- null once they have left
    name_taken_off_at  datetimeoffset(3)  NULL,      -- by the keeper. Then the made-up name stands in, for good

    CONSTRAINT pk_zone_cross PRIMARY KEY CLUSTERED (zone_cross_id),
    CONSTRAINT uq_zone_cross_public_id UNIQUE (public_id),
    CONSTRAINT uq_zone_cross_parents UNIQUE (region_zone_code, lower_parent, higher_parent),
    CONSTRAINT uq_zone_cross_name UNIQUE (region_zone_code, name),
    CONSTRAINT uq_zone_cross_made_up_name UNIQUE (region_zone_code, made_up_name),
    CONSTRAINT fk_zone_cross_park FOREIGN KEY (found_in) REFERENCES dbo.park (region_code),
    CONSTRAINT fk_zone_cross_finder FOREIGN KEY (finder_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_zone_cross_two_parents CHECK (lower_parent <> higher_parent),
    CONSTRAINT ck_zone_cross_name CHECK (DATALENGTH(name) > 0 AND DATALENGTH(name) = DATALENGTH(TRIM(name))),
    CONSTRAINT ck_zone_cross_found CHECK (
        (identified_at IS NULL AND found_in IS NULL AND finder_id IS NULL AND name_taken_off_at IS NULL AND name = made_up_name)
        OR (identified_at IS NOT NULL AND found_in IS NOT NULL)),
    CONSTRAINT ck_zone_cross_taken_off CHECK (name_taken_off_at IS NULL OR name = made_up_name),
    CONSTRAINT ck_zone_cross_identified_at_utc CHECK (DATEPART(TZOFFSET, identified_at) = 0),
    CONSTRAINT ck_zone_cross_name_taken_off_at_utc CHECK (DATEPART(TZOFFSET, name_taken_off_at) = 0)
);
CREATE INDEX ix_zone_cross_finder ON dbo.zone_cross (finder_id) WHERE finder_id IS NOT NULL;
CREATE INDEX ix_zone_cross_found_in ON dbo.zone_cross (found_in) WHERE found_in IS NOT NULL;
GO

ALTER TABLE dbo.bred_cross ADD
    zone_cross_id bigint NULL CONSTRAINT fk_bred_cross_zone_cross FOREIGN KEY REFERENCES dbo.zone_cross (zone_cross_id);  -- only for a park's
GO
ALTER TABLE dbo.bred_cross ADD CONSTRAINT ck_bred_cross_zone_cross CHECK (zone_cross_id IS NULL OR origin_id IS NULL);
CREATE INDEX ix_bred_cross_zone_cross ON dbo.bred_cross (zone_cross_id) WHERE zone_cross_id IS NOT NULL;

-- The names of a park's crosses are unique in dbo.zone_cross instead.
DROP INDEX uq_bred_cross_name ON dbo.bred_cross;
DROP INDEX uq_bred_cross_made_up_name ON dbo.bred_cross;
CREATE UNIQUE INDEX uq_bred_cross_name ON dbo.bred_cross (gardener_id, name) WHERE origin_id IS NULL AND zone_cross_id IS NULL;
CREATE UNIQUE INDEX uq_bred_cross_made_up_name ON dbo.bred_cross (gardener_id, made_up_name) WHERE origin_id IS NULL AND zone_cross_id IS NULL;
GO

-- As in 0038, and with who found a cross.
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
        UPDATE dbo.park_care SET gardener_id = NULL WHERE gardener_id = @gardener_id;  -- and becomes somebody in the journal
        DELETE dbo.park_stay WHERE gardener_id = @gardener_id;

        -- What they gave stays with whoever has it, without their name and without what they called their plants (ADR 0048, G10).
        UPDATE dbo.seed_gift
        SET seed_parent = IIF(bred_by_id = @gardener_id, JSON_MODIFY(seed_parent, '$.name', NULL), seed_parent),
            pollen_parent = IIF(bred_by_id = @gardener_id, JSON_MODIFY(pollen_parent, '$.name', NULL), pollen_parent),
            giver_id = NULLIF(giver_id, @gardener_id),
            bred_by_id = NULLIF(bred_by_id, @gardener_id)
        WHERE gardener_id <> @gardener_id AND (giver_id = @gardener_id OR bred_by_id = @gardener_id);
        UPDATE dbo.bred_cross SET named_by_id = NULL WHERE named_by_id = @gardener_id;
        UPDATE dbo.variety SET named_by_id = NULL WHERE named_by_id = @gardener_id;
        UPDATE dbo.zone_cross SET finder_id = NULL WHERE finder_id = @gardener_id;  -- somebody found it, and its name stays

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
