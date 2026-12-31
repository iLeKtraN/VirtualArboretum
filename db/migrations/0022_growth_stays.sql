/*
    0022_growth_stays.sql
    What the picture must remember, so that a part that has grown stays and a pruned flower is gone and
    a new one grows.
    Source: docs/adr/0040-growth-stays.md.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. A plant from before this has no size_share, and goes on from its life average at the next
    catch-up. Heads pruned before this can't be told any more, so none are counted here: the program finds
    them for a living plant by working its life out again.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

ALTER TABLE dbo.plant ADD
    size_share    decimal(7, 6)  NULL     CONSTRAINT ck_plant_size_share CHECK (size_share BETWEEN 0 AND 1),
    pruned_heads  smallint       NOT NULL CONSTRAINT df_plant_pruned_heads DEFAULT (0) CONSTRAINT ck_plant_pruned_heads CHECK (pruned_heads >= 0),
    new_heads     decimal(11, 6) NOT NULL CONSTRAINT df_plant_new_heads DEFAULT (0) CONSTRAINT ck_plant_new_heads CHECK (new_heads >= 0);
GO
