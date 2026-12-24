/*
    0011_plant_name.sql
    Lets a gardener name their plant. Optional. Decision: Colin, 2026-12-24 (KNOWN-GAPS G16, SPEC §7.4).
    Target: SQL Server 2025. Forward-only.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- No name is null, never an empty or padded text. DATALENGTH, because = ignores spaces at the end.
ALTER TABLE dbo.plant ADD
    name nvarchar(40) NULL
        CONSTRAINT ck_plant_name CHECK (DATALENGTH(name) > 0 AND DATALENGTH(name) = DATALENGTH(TRIM(name)));
GO

COMMIT TRANSACTION;
GO
