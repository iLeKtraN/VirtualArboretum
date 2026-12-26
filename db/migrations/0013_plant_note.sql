/*
    0013_plant_note.sql
    The gardener's own notes in a plant's journal. Source: docs/adr/0028-looking-back.md, docs/spec/phase-1b.md (P10, P11).
    Target: SQL Server 2025. Forward-only.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Unlike the logs, a note can be changed and deleted: it is the gardener's own, and nothing depends on it.
CREATE TABLE dbo.plant_note
(
    plant_note_id  bigint IDENTITY(1, 1) NOT NULL,
    public_id      uniqueidentifier      NOT NULL,  -- made up by the page, so that sending a note twice keeps one
    plant_id       bigint                NOT NULL,
    body           nvarchar(1000)        NOT NULL,
    written_at     datetimeoffset(3)     NOT NULL,
    edited_at      datetimeoffset(3)     NULL,

    CONSTRAINT pk_plant_note PRIMARY KEY CLUSTERED (plant_note_id),
    CONSTRAINT uq_plant_note_public_id UNIQUE (public_id),
    CONSTRAINT fk_plant_note_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_plant_note_body CHECK (DATALENGTH(body) > 0),
    CONSTRAINT ck_plant_note_written_at_utc CHECK (DATEPART(TZOFFSET, written_at) = 0),
    CONSTRAINT ck_plant_note_edited_at_utc CHECK (edited_at IS NULL OR DATEPART(TZOFFSET, edited_at) = 0)
);
GO

CREATE INDEX ix_plant_note_plant ON dbo.plant_note (plant_id, written_at);
GO

COMMIT TRANSACTION;
GO
