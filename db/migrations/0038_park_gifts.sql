/*
    0038_park_gifts.sql
    What a living park gives back: children among the wild plants, pollen for the gardens around it, care by its whole zone, and a journal.
    Source: docs/spec/phase-4.md (M37 to M42), docs/adr/0051-what-the-park-gives-back.md.
    Target: SQL Server 2025. Forward-only.

    One value in existing rows is changed: who watered a park is taken out of dbo.park_watering, because from now on the program keeps only who cared for a
    zone in a week. What a find is, and what pollen from outside is from, can now also be a cross.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- A find can be of a cross that comes from a living park. The finder gets a row of their own for it, as with a gift.
ALTER TABLE dbo.wild_find ALTER COLUMN kind_code varchar(32) NULL;
ALTER TABLE dbo.wild_find ADD
    bred_cross_id bigint NULL CONSTRAINT fk_wild_find_cross FOREIGN KEY REFERENCES dbo.bred_cross (bred_cross_id);
GO
ALTER TABLE dbo.wild_find ADD CONSTRAINT ck_wild_find_kind CHECK (IIF(kind_code IS NULL, 0, 1) + IIF(bred_cross_id IS NULL, 0, 1) = 1);
CREATE INDEX ix_wild_find_cross ON dbo.wild_find (bred_cross_id) WHERE bred_cross_id IS NOT NULL;
GO

-- So can pollen from outside, and it can be from the region's living park itself. Then it has no number among the week's wild plants.
ALTER TABLE dbo.outside_pollen DROP CONSTRAINT ck_outside_pollen_plant_number;
ALTER TABLE dbo.outside_pollen ALTER COLUMN kind_code varchar(32) NULL;
ALTER TABLE dbo.outside_pollen ALTER COLUMN plant_number smallint NULL;
ALTER TABLE dbo.outside_pollen ADD
    bred_cross_id  bigint         NULL CONSTRAINT fk_outside_pollen_cross FOREIGN KEY REFERENCES dbo.bred_cross (bred_cross_id),  -- the gardener's own row
    kind_codes     nvarchar(400)  NULL;  -- the kinds that the cross goes back to, as a JSON array: all have to be known before it can be identified
GO
ALTER TABLE dbo.outside_pollen ADD
    CONSTRAINT ck_outside_pollen_plant_number CHECK (plant_number > 0),
    CONSTRAINT ck_outside_pollen_kind CHECK (
        (kind_code IS NOT NULL AND bred_cross_id IS NULL AND kind_codes IS NULL) OR (kind_code IS NULL AND bred_cross_id IS NOT NULL AND kind_codes IS NOT NULL)),
    CONSTRAINT ck_outside_pollen_kind_codes CHECK (ISJSON(kind_codes, ARRAY) = 1);
CREATE INDEX ix_outside_pollen_cross ON dbo.outside_pollen (bred_cross_id) WHERE bred_cross_id IS NOT NULL;
GO

-- A found seed that is given on can be of a cross too. Only one from the seed shelf always has a kind.
ALTER TABLE dbo.seed_gift DROP CONSTRAINT ck_seed_gift_source;
GO
ALTER TABLE dbo.seed_gift ADD CONSTRAINT ck_seed_gift_source CHECK (
    (source_code = 'bred' AND generation > 0 AND pollinated_at IS NOT NULL AND seed_parent IS NOT NULL
        AND IIF(pollen_parent IS NULL, 1, 0) = is_pollen_unknown AND region_name IS NULL AND park_name IS NULL AND found_at IS NULL)
    OR (source_code <> 'bred' AND generation = 0 AND variety_id IS NULL AND pollinated_at IS NULL AND is_pollen_unknown = 0
        AND seed_parent IS NULL AND pollen_parent IS NULL
        AND ((source_code = 'found' AND region_name IS NOT NULL AND found_at IS NOT NULL)
            OR (source_code = 'shelf' AND kind_code IS NOT NULL AND region_name IS NULL AND park_name IS NULL AND found_at IS NULL))));
GO

-- Both begin when the program first runs with them, so that no week that somebody has seen changes and no pod appears in the past.
ALTER TABLE dbo.park ADD
    children_from date NULL CONSTRAINT ck_park_children_from CHECK (DATEDIFF(DAY, '19000101', children_from) % 7 = 0);  -- 1 January 1900 was a Monday
ALTER TABLE dbo.garden ADD
    park_from datetimeoffset(3) NULL CONSTRAINT ck_garden_park_from_utc CHECK (DATEPART(TZOFFSET, park_from) = 0);  -- as wild_from, for the living park's pollen
GO

-- The park's children among the wild plants of a week. Once a week is settled, it never changes, even if it has none.
CREATE TABLE dbo.park_week
(
    region_code  char(15)           NOT NULL,
    week_start   date               NOT NULL,  -- the Monday on which the region's week begins
    settled_at   datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_park_week PRIMARY KEY CLUSTERED (region_code, week_start),
    CONSTRAINT fk_park_week_park FOREIGN KEY (region_code) REFERENCES dbo.park (region_code),
    CONSTRAINT ck_park_week_week_start CHECK (DATEDIFF(DAY, '19000101', week_start) % 7 = 0),
    CONSTRAINT ck_park_week_settled_at_utc CHECK (DATEPART(TZOFFSET, settled_at) = 0)
);
GO

CREATE TABLE dbo.wild_child
(
    region_code        char(15)       NOT NULL,
    week_start         date           NOT NULL,
    child_number       tinyint        NOT NULL,
    kind_code          varchar(32)    NULL,      -- what it is: a founder's kind, or else a cross of the park's
    bred_cross_id      bigint         NULL,
    kind_codes         nvarchar(400)  NULL,      -- as in dbo.outside_pollen
    season_kind_code   varchar(32)    NOT NULL,  -- the kind whose seasons it keeps: that of the plant that bore it
    genome             nvarchar(max)  NOT NULL,  -- canonical, as in dbo.genome. Never sent out
    catalogue_version  int            NOT NULL,

    CONSTRAINT pk_wild_child PRIMARY KEY CLUSTERED (region_code, week_start, child_number),
    CONSTRAINT fk_wild_child_week FOREIGN KEY (region_code, week_start) REFERENCES dbo.park_week (region_code, week_start),
    CONSTRAINT fk_wild_child_kind FOREIGN KEY (kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_wild_child_cross FOREIGN KEY (bred_cross_id) REFERENCES dbo.bred_cross (bred_cross_id),
    CONSTRAINT fk_wild_child_season_kind FOREIGN KEY (season_kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_wild_child_catalogue FOREIGN KEY (catalogue_version) REFERENCES dbo.catalogue_version (catalogue_version),
    CONSTRAINT ck_wild_child_child_number CHECK (child_number BETWEEN 1 AND 4),
    CONSTRAINT ck_wild_child_kind CHECK (
        (kind_code IS NOT NULL AND bred_cross_id IS NULL AND kind_codes IS NULL) OR (kind_code IS NULL AND bred_cross_id IS NOT NULL AND kind_codes IS NOT NULL)),
    CONSTRAINT ck_wild_child_kind_codes CHECK (ISJSON(kind_codes, ARRAY) = 1)
);
GO

CREATE INDEX ix_wild_child_cross ON dbo.wild_child (bred_cross_id) WHERE bred_cross_id IS NOT NULL;
GO

-- Who cared for the parks of a zone in a week. Neither which park nor when or how often. Deleted after a year.
UPDATE dbo.park_watering SET gardener_id = NULL WHERE gardener_id IS NOT NULL;
CREATE TABLE dbo.park_care
(
    park_care_id      bigint    NOT NULL IDENTITY(1, 1),
    region_zone_code  char(15)  NOT NULL,  -- an H3 cell of size 2, which holds seven regions. Not one of dbo.zone, which are places with weather
    week_start        date      NOT NULL,
    gardener_id       bigint    NULL,      -- null once they have left

    CONSTRAINT pk_park_care PRIMARY KEY CLUSTERED (park_care_id),
    CONSTRAINT fk_park_care_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_park_care_week_start CHECK (DATEDIFF(DAY, '19000101', week_start) % 7 = 0)
);
GO

CREATE UNIQUE INDEX uq_park_care_gardener ON dbo.park_care (gardener_id, region_zone_code, week_start) WHERE gardener_id IS NOT NULL;
CREATE INDEX ix_park_care_week ON dbo.park_care (region_zone_code, week_start);
GO

-- Where a gardener said they are today, in another region of their zone. There is one at most, and it is deleted once the day is over.
CREATE TABLE dbo.park_stay
(
    gardener_id  bigint             NOT NULL,
    region_code  char(15)           NOT NULL,
    until        datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_park_stay PRIMARY KEY CLUSTERED (gardener_id),
    CONSTRAINT fk_park_stay_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_park_stay_until_utc CHECK (DATEPART(TZOFFSET, until) = 0)
);
GO

-- When beds without the stream were dry, for the journal.
CREATE TABLE dbo.park_dry_spell
(
    region_code  char(15)           NOT NULL,
    began_at     datetimeoffset(3)  NOT NULL,
    ended_at     datetimeoffset(3)  NULL,

    CONSTRAINT pk_park_dry_spell PRIMARY KEY CLUSTERED (region_code, began_at),
    CONSTRAINT fk_park_dry_spell_park FOREIGN KEY (region_code) REFERENCES dbo.park (region_code),
    CONSTRAINT ck_park_dry_spell_ended_at CHECK (ended_at >= began_at),
    CONSTRAINT ck_park_dry_spell_began_at_utc CHECK (DATEPART(TZOFFSET, began_at) = 0),
    CONSTRAINT ck_park_dry_spell_ended_at_utc CHECK (DATEPART(TZOFFSET, ended_at) = 0)
);
GO

-- Null until the gardener has chosen, so that the page can ask once. Until then they are somebody.
ALTER TABLE dbo.account ADD shows_name_in_park bit NULL;
GO

-- As in 0037, and with who cared for a zone's parks and who is on a journey.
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
