/*
    0020_varieties.sql
    Varieties that a gardener has named, and which plants carry their names.
    Source: docs/spec/phase-3.md (F26, F27), docs/adr/0036-pollen-and-seeds.md (Decision 6).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed: until now there were no varieties, so no plant belongs to one.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.variety
(
    variety_id   bigint             NOT NULL IDENTITY(1, 1),
    public_id    uniqueidentifier   NOT NULL CONSTRAINT df_variety_public_id DEFAULT (NEWID()),
    gardener_id  bigint             NOT NULL,
    name         nvarchar(40)       NOT NULL,
    looks        varchar(400)       NOT NULL,  -- what its plants have in common, all of it seen. Always written the same way, so that it can be compared
    named_at     datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_variety PRIMARY KEY CLUSTERED (variety_id),
    CONSTRAINT uq_variety_public_id UNIQUE (public_id),
    CONSTRAINT uq_variety_name UNIQUE (gardener_id, name),
    CONSTRAINT uq_variety_looks UNIQUE (gardener_id, looks),
    CONSTRAINT fk_variety_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_variety_name CHECK (DATALENGTH(name) > 0 AND DATALENGTH(name) = DATALENGTH(TRIM(name))),
    CONSTRAINT ck_variety_looks CHECK (ISJSON(looks, OBJECT) = 1),
    CONSTRAINT ck_variety_named_at_utc CHECK (DATEPART(TZOFFSET, named_at) = 0)
);
GO

-- Set when a line is named or its seed is sown, and taken away once the plant is seen to look different.
ALTER TABLE dbo.plant ADD
    variety_id bigint NULL CONSTRAINT fk_plant_variety FOREIGN KEY REFERENCES dbo.variety (variety_id);
GO

COMMIT TRANSACTION;
GO
