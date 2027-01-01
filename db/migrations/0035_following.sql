/*
    0035_following.sql
    Following a garden, and showing a flower to whoever gave its seed.
    Source: docs/spec/phase-4.md (M28, M29a), docs/adr/0048-giving-seeds.md (7B, 9A, G13 to G15).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. The procedure that removes a garden learns of the new tables.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- It counts while the garden is open and was not closed since: one opened later than this began has to be followed again (G14).
CREATE TABLE dbo.garden_follow
(
    follower_id      bigint             NOT NULL,
    owner_id         bigint             NOT NULL,
    since            datetimeoffset(3)  NOT NULL,
    flowers_until    datetimeoffset(3)  NOT NULL,  -- first flowers up to then are no news: told already, or older than this
    varieties_until  datetimeoffset(3)  NOT NULL,  -- the same for varieties

    CONSTRAINT pk_garden_follow PRIMARY KEY CLUSTERED (follower_id, owner_id),
    CONSTRAINT fk_garden_follow_follower FOREIGN KEY (follower_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_garden_follow_owner FOREIGN KEY (owner_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_garden_follow_other CHECK (follower_id <> owner_id),
    CONSTRAINT ck_garden_follow_since_utc CHECK (DATEPART(TZOFFSET, since) = 0),
    CONSTRAINT ck_garden_follow_flowers_until_utc CHECK (DATEPART(TZOFFSET, flowers_until) = 0),
    CONSTRAINT ck_garden_follow_varieties_until_utc CHECK (DATEPART(TZOFFSET, varieties_until) = 0)
);
GO
CREATE INDEX ix_garden_follow_owner ON dbo.garden_follow (owner_id);
GO

-- A plant from a gift whose flower was shown to the giver, which can be done once. The picture belongs to the giver's notice.
CREATE TABLE dbo.shown_flower
(
    plant_id   bigint             NOT NULL,
    shown_at   datetimeoffset(3)  NOT NULL,
    looks      nvarchar(max)      NOT NULL,  -- how it was at its best in flower
    notice_id  bigint             NULL,      -- null if the giver wants no such notices, or has left since

    CONSTRAINT pk_shown_flower PRIMARY KEY CLUSTERED (plant_id),
    CONSTRAINT fk_shown_flower_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_shown_flower_notice FOREIGN KEY (notice_id) REFERENCES dbo.notice (notice_id),
    CONSTRAINT ck_shown_flower_looks CHECK (ISJSON(looks, OBJECT) = 1),
    CONSTRAINT ck_shown_flower_shown_at_utc CHECK (DATEPART(TZOFFSET, shown_at) = 0)
);
GO
CREATE UNIQUE INDEX uq_shown_flower_notice ON dbo.shown_flower (notice_id) WHERE notice_id IS NOT NULL;
GO

INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('news', N'Gardens you follow', 90, N'First flowers and new varieties in the gardens that you follow.');
GO
INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('garden_followed', N'Follower', 200, N'Another gardener follows your garden. Told once for each.', 'visits', 'info'),
    ('garden_news', N'News', 210, N'A first flower or a new variety in a garden that you follow, at most once a day for each.', 'news', 'info'),
    ('flower_shown', N'Flower from your seed', 220, N'Another gardener shows you a flower that grew from a seed you gave.', 'gifts', 'info');
GO

-- As in 0034, and with these two tables and three kinds of notices.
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
        DELETE o FROM dbo.pollination AS o JOIN @pollinations AS gone ON gone.pollination_id = o.pollination_id;
        DELETE s FROM dbo.plant_sport AS s JOIN @plants AS p ON p.plant_id = s.plant_id;
        DELETE l FROM dbo.plant AS l JOIN @plants AS p ON p.plant_id = l.plant_id;
        DELETE dbo.wild_find WHERE gardener_id = @gardener_id;
        DELETE dbo.seed_gift WHERE gardener_id = @gardener_id;
        DELETE dbo.variety WHERE gardener_id = @gardener_id;
        DELETE dbo.bred_cross WHERE gardener_id = @gardener_id;

        -- The garden, and the weather of its place if nobody else lives there.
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
