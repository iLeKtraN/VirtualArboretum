/*
    0009_life_rules_version.sql
    Plant state format v1 amended in place: development.life_rules_version is required.
    Source: docs/adr/0017-catch-up-engine.md (accepted 2026-12-19), Decision 8B; amends ADR 0015.
    Target: SQL Server 2025. Forward-only.

    Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006); journaled in dbo.schema_version.
    Safe only while dbo.plant is empty; the script refuses otherwise.
    By hand, run only with sqlcmd -b: without it sqlcmd carries on after the refusal.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Format v1 amended in place (ADR 0017 8B): development.life_rules_version is required.
-- Safe only while dbo.plant has no rows; the script refuses otherwise.
IF EXISTS (SELECT 1 FROM dbo.plant)
    THROW 51040, 'dbo.plant has rows: amend state format v1 only while it is empty (ADR 0017).', 1;
GO

ALTER TABLE dbo.plant DROP CONSTRAINT ck_plant_state_shape;
GO

ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT ck_plant_state_shape
    CHECK (
        state_format_version = 1
        AND JSON_PATH_EXISTS(state, '$.needs.hydration') = 1
        AND JSON_PATH_EXISTS(state, '$.needs.nutrients') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.band') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.stress') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.average') = 1
        AND JSON_PATH_EXISTS(state, '$.condition.size_loss') = 1
        AND JSON_PATH_EXISTS(state, '$.development.cycle') = 1
        AND JSON_PATH_EXISTS(state, '$.development.flush') = 1
        AND JSON_PATH_EXISTS(state, '$.development.deadhead_offset_s') = 1
        AND JSON_PATH_EXISTS(state, '$.development.rebloom_offset_s') = 1
        AND JSON_PATH_EXISTS(state, '$.development.life_rules_version') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.spent_flowers') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.damaged_growth') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.removed_branches') = 1
        AND JSON_PATH_EXISTS(state, '$.dormancy') = 1
        AND JSON_PATH_EXISTS(state, '$.discovered_traits') = 1
    );
GO

COMMIT TRANSACTION;
GO
