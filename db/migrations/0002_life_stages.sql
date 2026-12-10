/*
    0002_life_stages.sql
    Life cycle stage codes and care action codes. Source: docs/adr/0010-life-cycle-stages.md (accepted 2026-12-10)
    and docs/adr/0008-care-and-neglect.md (care action codes). Target: SQL Server 2025. Forward-only.

    Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006); journaled in dbo.schema_version.
    WITH CHECK validates existing rows: the script fails, and the transaction rolls back, if any row breaks a rule.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- Six stages for every growth form (ADR 0010 Decision 1). Alive, condition and dormancy are separate axes.
ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT ck_plant_stage
    CHECK (stage IN ('seed', 'seedling', 'vegetative', 'flowering', 'seeding', 'senescent'));
GO

-- A dead plant predicts nothing, so the notice job can never pick one up (ADR 0010 Decision 7).
ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT ck_plant_dead_no_next_event
    CHECK (is_alive = 1 OR next_event_at IS NULL);
GO

-- Care actions settled by ADR 0008. plant_event.kind stays open.
ALTER TABLE dbo.care_event WITH CHECK ADD CONSTRAINT ck_care_event_action
    CHECK (action IN ('water', 'feed', 'prune'));
GO

COMMIT TRANSACTION;
GO
