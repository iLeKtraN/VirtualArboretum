/*
    0034_gifts.sql
    Seeds that one gardener gave another, with a label that stands by itself, and seeds that were let go.
    Source: docs/spec/phase-4.md (M23 to M27, M29b), docs/adr/0048-giving-seeds.md.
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

CREATE TABLE dbo.gift_source
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_gift_source PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_gift_source_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.gift_source (code, name, sort_order, description) VALUES
    ('bred',  N'Bred',      10, N'From a pod in somebody''s garden.'),
    ('found', N'Found',     20, N'Found in the wild.'),
    ('shelf', N'In season', 30, N'A seed of a season, taken from the seed shelf.');
GO

-- Null until the gardener has chosen, so that the page can ask once. Until then nobody can give them anything.
ALTER TABLE dbo.garden_door ADD takes_gifts bit NULL;
GO

-- A cross or variety that came with a gift keeps its name (ADR 0048, 3A). It has a row of its own in the garden it came to, and points to nothing in
-- another's: origin_id is the public_id of the one that it came from, whether that is still there or not, so that the same one is known again.
ALTER TABLE dbo.bred_cross ADD
    origin_id           uniqueidentifier  NULL,
    named_by_id         bigint            NULL CONSTRAINT fk_bred_cross_named_by FOREIGN KEY REFERENCES dbo.gardener (gardener_id),
    seed_parent_name    nvarchar(100)     NULL,  -- what its two parents were called, in place of the four columns for that
    pollen_parent_name  nvarchar(100)     NULL;
ALTER TABLE dbo.variety ADD
    origin_id    uniqueidentifier  NULL,
    named_by_id  bigint            NULL CONSTRAINT fk_variety_named_by FOREIGN KEY REFERENCES dbo.gardener (gardener_id);
GO

ALTER TABLE dbo.bred_cross DROP CONSTRAINT ck_bred_cross_seed, ck_bred_cross_pollen, ck_bred_cross_two_parents,
    uq_bred_cross_parents, uq_bred_cross_name, uq_bred_cross_made_up_name;
ALTER TABLE dbo.variety DROP CONSTRAINT uq_variety_name, uq_variety_looks;
GO
ALTER TABLE dbo.bred_cross ADD
    CONSTRAINT ck_bred_cross_seed CHECK (IIF(seed_kind_code IS NULL, 0, 1) + IIF(seed_cross_id IS NULL, 0, 1) = IIF(origin_id IS NULL, 1, 0)),
    CONSTRAINT ck_bred_cross_pollen CHECK (IIF(pollen_kind_code IS NULL, 0, 1) + IIF(pollen_cross_id IS NULL, 0, 1) = IIF(origin_id IS NULL, 1, 0)),
    CONSTRAINT ck_bred_cross_two_parents CHECK (lower_parent <> higher_parent OR origin_id IS NOT NULL),
    CONSTRAINT ck_bred_cross_origin CHECK (
        (origin_id IS NULL AND named_by_id IS NULL AND seed_parent_name IS NULL AND pollen_parent_name IS NULL)
        OR (origin_id IS NOT NULL AND seed_parent_name IS NOT NULL AND pollen_parent_name IS NOT NULL));
ALTER TABLE dbo.variety ADD CONSTRAINT ck_variety_origin CHECK (origin_id IS NOT NULL OR named_by_id IS NULL);
GO

-- What was unique before still is among the gardener's own. What came with gifts can be called the same.
CREATE UNIQUE INDEX uq_bred_cross_parents ON dbo.bred_cross (gardener_id, lower_parent, higher_parent) WHERE origin_id IS NULL;
CREATE UNIQUE INDEX uq_bred_cross_name ON dbo.bred_cross (gardener_id, name) WHERE origin_id IS NULL;
CREATE UNIQUE INDEX uq_bred_cross_made_up_name ON dbo.bred_cross (gardener_id, made_up_name) WHERE origin_id IS NULL;
CREATE UNIQUE INDEX uq_bred_cross_origin ON dbo.bred_cross (gardener_id, origin_id) WHERE origin_id IS NOT NULL;
CREATE INDEX ix_bred_cross_gardener ON dbo.bred_cross (gardener_id);
CREATE INDEX ix_bred_cross_named_by ON dbo.bred_cross (named_by_id) WHERE named_by_id IS NOT NULL;
CREATE UNIQUE INDEX uq_variety_name ON dbo.variety (gardener_id, name) WHERE origin_id IS NULL;
CREATE UNIQUE INDEX uq_variety_looks ON dbo.variety (gardener_id, looks) WHERE origin_id IS NULL;
CREATE UNIQUE INDEX uq_variety_origin ON dbo.variety (gardener_id, origin_id) WHERE origin_id IS NOT NULL;
CREATE INDEX ix_variety_gardener ON dbo.variety (gardener_id);
CREATE INDEX ix_variety_named_by ON dbo.variety (named_by_id) WHERE named_by_id IS NOT NULL;
GO

-- Up to three seeds of one sort, given at once, and the label that came with them. It is written once, and belongs to whoever has the seeds.
CREATE TABLE dbo.seed_gift
(
    seed_gift_id       bigint             NOT NULL IDENTITY(1, 1),
    public_id          uniqueidentifier   NOT NULL CONSTRAINT df_seed_gift_public_id DEFAULT (NEWID()),
    gardener_id        bigint             NOT NULL,  -- who got it
    giver_id           bigint             NULL,      -- null once they have left
    client_request_id  uniqueidentifier   NOT NULL,
    given_at           datetimeoffset(3)  NOT NULL,
    source_code        varchar(32)        NOT NULL,
    bred_by_id         bigint             NULL,      -- who bred or found it, if that is known and they haven't left
    kind_code          varchar(32)        NULL,      -- what the seeds are: a founder's kind, or else a cross of the gardener's
    bred_cross_id      bigint             NULL,
    variety_id         bigint             NULL,
    generation         smallint           NOT NULL,
    pollinated_at      datetimeoffset(3)  NULL,
    is_pollen_unknown  bit                NOT NULL,  -- an insect brought it, and the giver hadn't identified the cross
    seed_parent        nvarchar(max)      NULL,      -- {"id", "name", "kind", "looks", "traits"}: how the parent looked in flower, as the giver saw it
    pollen_parent      nvarchar(max)      NULL,
    region_name        nvarchar(100)      NULL,      -- where it was found
    park_name          nvarchar(200)      NULL,
    found_at           datetimeoffset(3)  NULL,

    CONSTRAINT pk_seed_gift PRIMARY KEY CLUSTERED (seed_gift_id),
    CONSTRAINT uq_seed_gift_public_id UNIQUE (public_id),
    CONSTRAINT fk_seed_gift_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_seed_gift_giver FOREIGN KEY (giver_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_seed_gift_bred_by FOREIGN KEY (bred_by_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_seed_gift_source FOREIGN KEY (source_code) REFERENCES dbo.gift_source (code),
    CONSTRAINT fk_seed_gift_kind FOREIGN KEY (kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_seed_gift_cross FOREIGN KEY (bred_cross_id) REFERENCES dbo.bred_cross (bred_cross_id),
    CONSTRAINT fk_seed_gift_variety FOREIGN KEY (variety_id) REFERENCES dbo.variety (variety_id),
    CONSTRAINT ck_seed_gift_giver CHECK (giver_id <> gardener_id),
    CONSTRAINT ck_seed_gift_kind CHECK (IIF(kind_code IS NULL, 0, 1) + IIF(bred_cross_id IS NULL, 0, 1) = 1),
    CONSTRAINT ck_seed_gift_source CHECK (
        (source_code = 'bred' AND generation > 0 AND pollinated_at IS NOT NULL AND seed_parent IS NOT NULL
            AND IIF(pollen_parent IS NULL, 1, 0) = is_pollen_unknown AND region_name IS NULL AND park_name IS NULL AND found_at IS NULL)
        OR (source_code <> 'bred' AND generation = 0 AND kind_code IS NOT NULL AND variety_id IS NULL AND pollinated_at IS NULL AND is_pollen_unknown = 0
            AND seed_parent IS NULL AND pollen_parent IS NULL
            AND ((source_code = 'found' AND region_name IS NOT NULL AND found_at IS NOT NULL)
                OR (source_code = 'shelf' AND region_name IS NULL AND park_name IS NULL AND found_at IS NULL)))),
    CONSTRAINT ck_seed_gift_seed_parent CHECK (ISJSON(seed_parent, OBJECT) = 1),
    CONSTRAINT ck_seed_gift_pollen_parent CHECK (ISJSON(pollen_parent, OBJECT) = 1),
    CONSTRAINT ck_seed_gift_given_at_utc CHECK (DATEPART(TZOFFSET, given_at) = 0),
    CONSTRAINT ck_seed_gift_pollinated_at_utc CHECK (DATEPART(TZOFFSET, pollinated_at) = 0),
    CONSTRAINT ck_seed_gift_found_at_utc CHECK (DATEPART(TZOFFSET, found_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_seed_gift_request ON dbo.seed_gift (giver_id, client_request_id) WHERE giver_id IS NOT NULL;
CREATE INDEX ix_seed_gift_gardener ON dbo.seed_gift (gardener_id);
CREATE INDEX ix_seed_gift_bred_by ON dbo.seed_gift (bred_by_id) WHERE bred_by_id IS NOT NULL;
GO

-- The seeds of a gift. Each is in the drawer until it is sown, given on or let go.
CREATE TABLE dbo.given_seed
(
    seed_gift_id  bigint             NOT NULL,
    seed_number   tinyint            NOT NULL,
    genome_id     bigint             NOT NULL,
    plant_id      bigint             NULL,      -- what became of it
    gone_at       datetimeoffset(3)  NULL,      -- when it left the drawer without being sown
    was_given     bit                NOT NULL CONSTRAINT df_given_seed_was_given DEFAULT (0),  -- and whether to somebody else

    CONSTRAINT pk_given_seed PRIMARY KEY CLUSTERED (seed_gift_id, seed_number),
    CONSTRAINT fk_given_seed_gift FOREIGN KEY (seed_gift_id) REFERENCES dbo.seed_gift (seed_gift_id),
    CONSTRAINT fk_given_seed_genome FOREIGN KEY (genome_id) REFERENCES dbo.genome (genome_id),
    CONSTRAINT fk_given_seed_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_given_seed_number CHECK (seed_number BETWEEN 1 AND 3),
    CONSTRAINT ck_given_seed_gone CHECK ((gone_at IS NULL AND was_given = 0) OR (gone_at IS NOT NULL AND plant_id IS NULL)),
    CONSTRAINT ck_given_seed_gone_at_utc CHECK (DATEPART(TZOFFSET, gone_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_given_seed_plant ON dbo.given_seed (plant_id) WHERE plant_id IS NOT NULL;
GO

-- The same for the three other sorts of seeds in a drawer. Their rows stay, so that a pod still knows what was taken from it, and a week its finds.
ALTER TABLE dbo.bred_seed ADD
    gone_at    datetimeoffset(3)  NULL,
    was_given  bit                NOT NULL CONSTRAINT df_bred_seed_was_given DEFAULT (0);
ALTER TABLE dbo.taken_seed ADD
    gone_at    datetimeoffset(3)  NULL,
    was_given  bit                NOT NULL CONSTRAINT df_taken_seed_was_given DEFAULT (0);
ALTER TABLE dbo.wild_find ADD
    gone_at    datetimeoffset(3)  NULL,
    was_given  bit                NOT NULL CONSTRAINT df_wild_find_was_given DEFAULT (0);
GO
ALTER TABLE dbo.bred_seed ADD
    CONSTRAINT ck_bred_seed_gone CHECK ((gone_at IS NULL AND was_given = 0) OR (gone_at IS NOT NULL AND plant_id IS NULL)),
    CONSTRAINT ck_bred_seed_gone_at_utc CHECK (DATEPART(TZOFFSET, gone_at) = 0);
ALTER TABLE dbo.taken_seed ADD
    CONSTRAINT ck_taken_seed_gone CHECK ((gone_at IS NULL AND was_given = 0) OR (gone_at IS NOT NULL AND plant_id IS NULL)),
    CONSTRAINT ck_taken_seed_gone_at_utc CHECK (DATEPART(TZOFFSET, gone_at) = 0);
ALTER TABLE dbo.wild_find ADD
    CONSTRAINT ck_wild_find_gone CHECK (gone_at IS NOT NULL OR was_given = 0),
    CONSTRAINT ck_wild_find_gone_at_utc CHECK (DATEPART(TZOFFSET, gone_at) = 0);
GO

-- The gift a plant came from.
ALTER TABLE dbo.plant ADD seed_gift_id bigint NULL CONSTRAINT fk_plant_seed_gift FOREIGN KEY REFERENCES dbo.seed_gift (seed_gift_id);
ALTER TABLE dbo.plant DROP CONSTRAINT ck_plant_one_source;
GO
ALTER TABLE dbo.plant ADD CONSTRAINT ck_plant_one_source CHECK (
    IIF(pollination_id IS NULL, 0, 1) + IIF(wild_find_id IS NULL, 0, 1) + IIF(seed_gift_id IS NULL, 0, 1) <= 1);
CREATE INDEX ix_plant_seed_gift ON dbo.plant (seed_gift_id) WHERE seed_gift_id IS NOT NULL;
GO

INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('gifts', N'Gifts', 80, N'Seeds that others give you.');
GO
INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('seed_given', N'Gift', 190, N'Another gardener gave you seeds.', 'gifts', 'info');
GO

-- As in 0033, and with gifts: those they got go, and those they gave stay.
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

        -- Notices: their own, and those that tell others of their visits and gifts.
        DECLARE @notices TABLE (notice_id bigint NOT NULL PRIMARY KEY);
        INSERT @notices
        SELECT notice_id FROM dbo.notice
        WHERE gardener_id = @gardener_id
           OR (kind_code = 'garden_visited' AND dedupe_key LIKE 'garden_visited:' + LOWER(CONVERT(char(36), @public_id)) + ':%')
           OR (kind_code = 'seed_given' AND dedupe_key LIKE 'seed_given:' + LOWER(CONVERT(char(36), @public_id)) + ':%');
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
