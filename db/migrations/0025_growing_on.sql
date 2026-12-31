/*
    0025_growing_on.sql
    How far a plant's height and nodes have come, and the notice that it outgrows the greenhouse.
    Source: docs/adr/0043-the-first-tree.md, Decisions 8 and 13.
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. The height of a plant from before this goes by its age, as it always did.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- In biological seconds. Both wait while a plant is in bud, in flower or in seed after its first flowering, and the height at a ceiling too.
ALTER TABLE dbo.plant ADD
    height_seconds  bigint  NULL     CONSTRAINT ck_plant_height_seconds CHECK (height_seconds >= 0),
    node_seconds    bigint  NOT NULL CONSTRAINT df_plant_node_seconds DEFAULT (0) CONSTRAINT ck_plant_node_seconds CHECK (node_seconds >= 0);
GO

INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('outgrowing', N'Outgrowing the greenhouse', 160, N'The plant is nearly as tall as the greenhouse allows, and can be moved outdoors.', 'growth', 'notable');
GO
