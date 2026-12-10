/*
    0007_plant_state_check.sql
    Shape check for plant.state format version 1. Source: docs/adr/0015-plant-state-format-v1.md (accepted 2026-12-10).
    Target: SQL Server 2025. Forward-only.

    Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006); journaled in dbo.schema_version.
    Checks only the version and the required paths; value ranges belong to the plant core (ADR 0015 Decision 5B).
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Known format versions and their required paths (ADR 0015). A new version replaces this constraint,
-- keeping each older branch while rows of that version remain.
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
        AND JSON_PATH_EXISTS(state, '$.pruning.spent_flowers') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.damaged_growth') = 1
        AND JSON_PATH_EXISTS(state, '$.pruning.removed_branches') = 1
        AND JSON_PATH_EXISTS(state, '$.dormancy') = 1
        AND JSON_PATH_EXISTS(state, '$.discovered_traits') = 1
    );
GO

COMMIT TRANSACTION;
GO
