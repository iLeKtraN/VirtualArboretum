/*
    0012_backup_notice.sql
    A kind of notice about the arboretum itself: backups have stopped. Source: docs/adr/0027-failed-backup-notice.md.
    Target: SQL Server 2025. Forward-only. Lookup rows only (ADR 0011).
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('arboretum', N'The arboretum', 40, N'The computer and program behind it, not a plant.');
GO

INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('backup_failed', N'Backup failed', 130, N'There has been no good backup for more than a day.', 'arboretum', 'important');
GO

COMMIT TRANSACTION;
GO
