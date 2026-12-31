/*
    0024_place_time_zone.sql
    The time zone at the middle of each hexagon, for the clock on the page.
    Source: docs/adr/0042-the-sky-at-the-place.md, Decision 3.
    Target: SQL Server 2025. Forward-only.

    No existing row is changed. The API fills the column in from Open-Meteo.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- A name such as America/Los_Angeles, or null until it is known. Plants, notices and shelf dates never go by it.
ALTER TABLE dbo.zone ADD
    time_zone varchar(64) NULL CONSTRAINT ck_zone_time_zone CHECK (time_zone <> '' AND time_zone NOT LIKE '%[^A-Za-z0-9_+/-]%');
GO
