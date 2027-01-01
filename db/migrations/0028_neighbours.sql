/*
    0028_neighbours.sql
    Which plant beside another was stressed as a day began. By that a plant that warns its neighbours shows it (WRN).
    Source: docs/adr/0044-soil-shade-and-seedlings.md, E13.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. Days before this have no neighbour, so every replay stays as it was.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE dbo.plant_day ADD
    stressed_neighbour_id bigint NULL CONSTRAINT fk_plant_day_stressed_neighbour FOREIGN KEY REFERENCES dbo.plant (plant_id); -- the first by place, if there are more
GO

-- For the journal of the plant that was stressed.
CREATE INDEX ix_plant_day_stressed_neighbour ON dbo.plant_day (stressed_neighbour_id, since) WHERE stressed_neighbour_id IS NOT NULL;
GO

COMMIT TRANSACTION;
GO
