/*
    0004_sort_order_gaps.sql
    Lookup tables use sort_order in steps of 10 (10, 20, 30, ...) so a new row can slot in between without
    renumbering. Convention recorded in AGENTS.md and ADR 0011 (Colin, 2026-12-10). Target: SQL Server 2025. Forward-only.
    A single UPDATE per table is safe with the unique constraint: SQL Server checks it at the end of the statement.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

UPDATE dbo.life_stage  SET sort_order = sort_order * 10;
GO
UPDATE dbo.care_action SET sort_order = sort_order * 10;
GO

COMMIT TRANSACTION;
GO
