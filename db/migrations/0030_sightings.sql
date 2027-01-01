/*
    0030_sightings.sql
    Sightings of the season: a kind of notice, and those that a gardener noted in their journal.
    Source: docs/spec/phase-4.md (M9), docs/adr/0046-the-wild.md (6B).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. The sightings themselves are never stored: they follow from the region and the year.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('wild', N'The wild', 60, N'What can be seen in your region for a while.');
GO

INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('sighting', N'Sighting', 170, N'Something worth seeing in the wild, for two weeks.', 'wild', 'info');
GO

-- Like a plant note, it is the gardener's own: it can be changed and deleted, and nothing depends on it.
CREATE TABLE dbo.sighting_note
(
    sighting_note_id  bigint             NOT NULL IDENTITY(1, 1),
    public_id         uniqueidentifier   NOT NULL CONSTRAINT df_sighting_note_public_id DEFAULT (NEWID()),
    gardener_id       bigint             NOT NULL,
    region_code       char(15)           NOT NULL,  -- an H3 cell of size 3, about 120 km across
    week_start        date               NOT NULL,  -- the Monday on which the sighting began
    sighting_code     varchar(32)        NOT NULL,  -- as in wild/sightings.json
    name              nvarchar(100)      NOT NULL,  -- as it, the region and the park were called then
    region_name       nvarchar(100)      NOT NULL,
    park_name         nvarchar(200)      NOT NULL,
    body              nvarchar(1000)     NULL,      -- null if noted without words
    noted_at          datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_sighting_note PRIMARY KEY CLUSTERED (sighting_note_id),
    CONSTRAINT uq_sighting_note_public_id UNIQUE (public_id),
    CONSTRAINT uq_sighting_note_sighting UNIQUE (gardener_id, region_code, week_start),
    CONSTRAINT fk_sighting_note_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_sighting_note_week_start CHECK (DATEDIFF(DAY, '19000101', week_start) % 7 = 0),  -- 1 January 1900 was a Monday
    CONSTRAINT ck_sighting_note_body CHECK (body IS NULL OR DATALENGTH(body) > 0),
    CONSTRAINT ck_sighting_note_noted_at_utc CHECK (DATEPART(TZOFFSET, noted_at) = 0)
);
GO

COMMIT TRANSACTION;
GO
