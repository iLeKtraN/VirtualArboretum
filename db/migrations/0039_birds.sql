/*
    0039_birds.sql
    Where the bird came from that brought the seed of a wild plant.
    Source: docs/spec/phase-4.md (M44), docs/adr/0052-birds-between-zones.md (V4).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- What that region was called, as with region_name. Null for a plant whose seed no bird brought.
ALTER TABLE dbo.wild_find ADD brought_from nvarchar(100) NULL;
ALTER TABLE dbo.seed_gift ADD brought_from nvarchar(100) NULL;
GO
ALTER TABLE dbo.seed_gift ADD CONSTRAINT ck_seed_gift_brought_from CHECK (brought_from IS NULL OR source_code = 'found');
GO

COMMIT TRANSACTION;
GO
