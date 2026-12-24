/*
    0010_touch_action.sql
    Adds the care action 'touch': the first tap that makes touch-closing leaves close, recorded so the trait can be
    discovered during catch-up. Decision: docs/adr/0021-sports-and-trait-discovery.md, 2B (Colin, 2026-12-24).
    Target: SQL Server 2025. Forward-only.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

INSERT dbo.care_action (code, name, sort_order, description) VALUES
    ('touch', N'Touch', 40, N'The first tap that makes touch-closing leaves close. Later taps are not recorded.');
GO

COMMIT TRANSACTION;
GO
