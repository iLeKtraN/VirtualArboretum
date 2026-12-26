/*
    0019_insects.sql
    Insects that carry pollen outdoors, and crosses that nobody has identified yet.
    Source: docs/spec/phase-3.md (F15, F24), docs/adr/0036-pollen-and-seeds.md.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row of a plant is changed. A garden gets its row when the program first works it out, so no insect came before.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- What a garden remembers as a whole, apart from its plants.
CREATE TABLE dbo.garden
(
    gardener_id    bigint             NOT NULL,
    random_seed    bigint             NOT NULL,  -- decides where insects go. Never sent out
    insects_until  datetimeoffset(3)  NOT NULL,  -- the hours before this are worked out

    CONSTRAINT pk_garden PRIMARY KEY CLUSTERED (gardener_id),
    CONSTRAINT fk_garden_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_garden_insects_until_utc CHECK (DATEPART(TZOFFSET, insects_until) = 0)
);
GO

INSERT dbo.pollination_way (code, name, sort_order, description) VALUES
    ('by_insects', N'By insects', 30, N'An insect brought the pollen from an open flower outdoors.');
GO

ALTER TABLE dbo.pollination ADD CONSTRAINT ck_pollination_by_insects CHECK (way_code <> 'by_insects' OR pod_number IS NOT NULL);
GO

-- To find quickly whether a plant noted that it rejects its own pollen.
CREATE INDEX ix_pollination_rejected ON dbo.pollination (plant_id) INCLUDE (way_code) WHERE pod_number IS NULL;
GO

-- Null for a cross that insects made and the gardener hasn't identified. Until now only gardeners made crosses.
ALTER TABLE dbo.bred_cross ADD
    identified_at datetimeoffset(3) NULL CONSTRAINT ck_bred_cross_identified_at_utc CHECK (DATEPART(TZOFFSET, identified_at) = 0);
GO

UPDATE c
SET identified_at = (SELECT MIN(o.pollinated_at) FROM dbo.pollination AS o WHERE o.bred_cross_id = c.bred_cross_id)
FROM dbo.bred_cross AS c;
GO

COMMIT TRANSACTION;
GO
