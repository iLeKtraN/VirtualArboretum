/*
    0033_leaving.sql
    Somebody leaves, or the keeper removes a guest: after seven days everything of theirs is deleted.
    Source: docs/spec/phase-4.md (M20, M21), docs/adr/0047-gardeners-and-visits.md (6B, Y13, Y14).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. Ten triggers that refused every deletion now let one pass: what belongs to a guest who is leaving,
    while dbo.remove_gardener runs. They still refuse every change.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE dbo.account ADD
    leaving_since  datetimeoffset(3)  NULL;  -- when they left, or the keeper removed them. Null while they stay
GO

ALTER TABLE dbo.account ADD
    CONSTRAINT ck_account_keeper_never_leaves CHECK (is_keeper = 0 OR leaving_since IS NULL),
    CONSTRAINT ck_account_leaving_since_utc CHECK (DATEPART(TZOFFSET, leaving_since) = 0);
GO

-- Whose garden is being removed on this connection, or null. Never the keeper's, nor that of somebody who isn't leaving, whatever the connection says.
CREATE FUNCTION dbo.removed_gardener()
RETURNS bigint
AS
BEGIN
    RETURN (SELECT gardener_id FROM dbo.account
            WHERE gardener_id = CONVERT(bigint, SESSION_CONTEXT(N'removed_gardener')) AND is_keeper = 0 AND leaving_since IS NOT NULL);
END;
GO

/* ---------------------------------------------------------------- what never changes, but for somebody who leaves */
CREATE OR ALTER TRIGGER dbo.trg_plant_sport_append_only ON dbo.plant_sport
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = d.plant_id WHERE p.gardener_id <> @leaver)
        THROW 51001, 'plant_sport is append-only (ADR 0005).', 1;

    DELETE t FROM dbo.plant_sport AS t JOIN deleted AS d ON t.plant_sport_id = d.plant_sport_id;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_care_event_append_only ON dbo.care_event
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = d.plant_id WHERE p.gardener_id <> @leaver)
        THROW 51002, 'care_event is append-only (ADR 0001, ADR 0005).', 1;

    DELETE t FROM dbo.care_event AS t JOIN deleted AS d ON t.care_event_id = d.care_event_id;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_plant_event_append_only ON dbo.plant_event
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = d.plant_id WHERE p.gardener_id <> @leaver)
        THROW 51003, 'plant_event is append-only (ADR 0005).', 1;

    DELETE t FROM dbo.plant_event AS t JOIN deleted AS d ON t.plant_event_id = d.plant_event_id;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_plant_guess_immutable ON dbo.plant_guess
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = d.plant_id WHERE p.gardener_id <> @leaver)
        THROW 51050, 'plant_guess rows are immutable (ADR 0028).', 1;

    DELETE t FROM dbo.plant_guess AS t JOIN deleted AS d ON t.plant_id = d.plant_id AND t.kind_code = d.kind_code;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_pollination_immutable ON dbo.pollination
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = d.plant_id WHERE p.gardener_id <> @leaver)
        THROW 51060, 'pollination rows are immutable (ADR 0036).', 1;

    DELETE t FROM dbo.pollination AS t JOIN deleted AS d ON t.pollination_id = d.pollination_id;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_plant_day_immutable ON dbo.plant_day
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = d.plant_id WHERE p.gardener_id <> @leaver)
        THROW 51063, 'plant_day rows are immutable: what a plant got on a day it has lived never changes (ADR 0044).', 1;

    DELETE t FROM dbo.plant_day AS t JOIN deleted AS d ON t.plant_id = d.plant_id AND t.since = d.since;
END;
GO

-- Genomes and places can be shared. A foreign key keeps a genome that anything else has.
CREATE OR ALTER TRIGGER dbo.trg_genome_immutable ON dbo.genome
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        THROW 51000, 'genome rows are immutable (ADR 0005).', 1;

    DELETE t FROM dbo.genome AS t JOIN deleted AS d ON t.genome_id = d.genome_id;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_zone_climate_immutable ON dbo.zone_climate
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d JOIN dbo.gardener AS g ON g.zone_code = d.zone_code)
        THROW 51060, 'zone_climate rows are immutable (ADR 0030).', 1;

    DELETE t FROM dbo.zone_climate AS t JOIN deleted AS d ON t.zone_code = d.zone_code AND t.month = d.month;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_weather_hour_immutable ON dbo.weather_hour
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF @leaver IS NULL OR EXISTS (SELECT 1 FROM inserted)
        OR EXISTS (SELECT 1 FROM deleted AS d JOIN dbo.gardener AS g ON g.zone_code = d.zone_code)
        THROW 51061, 'weather_hour rows are immutable: weather that has passed never changes (ADR 0030).', 1;

    DELETE t FROM dbo.weather_hour AS t JOIN deleted AS d ON t.zone_code = d.zone_code AND t.starts_at = d.starts_at;
END;
GO

ALTER TRIGGER dbo.trg_plant_spot_past ON dbo.plant_spot
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @leaver bigint = dbo.removed_gardener();
    IF EXISTS (
        SELECT 1
        FROM (SELECT plant_id, since, 0 AS is_deleted FROM inserted UNION ALL SELECT plant_id, since, 1 FROM deleted) AS changed
        INNER LOOP JOIN dbo.plant AS p WITH (FORCESEEK) ON p.plant_id = changed.plant_id
        WHERE changed.since < p.state_as_of AND (changed.is_deleted = 0 OR @leaver IS NULL OR p.gardener_id <> @leaver))
        THROW 51062, 'plant_spot: where a plant was in hours it has lived never changes (ADR 0030).', 1;
END;
GO

/* ---------------------------------------------------------------- the one way to remove a garden */
-- Deletes a guest who left seven days ago or more, with all that is theirs, or nothing if anything goes wrong. Nobody else's rows are touched,
-- but for notices that say this guest visited. A table added later that points to a gardener or a plant has to be added here: until then its
-- foreign key stops this, and so does a test.
CREATE PROCEDURE dbo.remove_gardener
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
        UNION SELECT genome_id FROM dbo.wild_find WHERE gardener_id = @gardener_id;

        -- Notices: their own, and those that tell others of their visits.
        DECLARE @notices TABLE (notice_id bigint NOT NULL PRIMARY KEY);
        INSERT @notices
        SELECT notice_id FROM dbo.notice
        WHERE gardener_id = @gardener_id OR (kind_code = 'garden_visited' AND dedupe_key LIKE 'garden_visited:' + LOWER(CONVERT(char(36), @public_id)) + ':%');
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

        -- Seeds, pods and plants, which point to each other.
        DELETE dbo.ground_seed WHERE gardener_id = @gardener_id;
        DELETE dbo.taken_seed WHERE gardener_id = @gardener_id;
        DELETE b FROM dbo.bred_seed AS b JOIN @pollinations AS o ON o.pollination_id = b.pollination_id;
        UPDATE l SET pollination_id = NULL FROM dbo.plant AS l JOIN @plants AS p ON p.plant_id = l.plant_id WHERE l.pollination_id IS NOT NULL;
        DELETE o FROM dbo.pollination AS o JOIN @pollinations AS gone ON gone.pollination_id = o.pollination_id;
        DELETE s FROM dbo.plant_sport AS s JOIN @plants AS p ON p.plant_id = s.plant_id;
        DELETE l FROM dbo.plant AS l JOIN @plants AS p ON p.plant_id = l.plant_id;
        DELETE dbo.wild_find WHERE gardener_id = @gardener_id;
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
