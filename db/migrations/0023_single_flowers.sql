/*
    0023_single_flowers.sql
    On which flower a pod grows.
    Source: docs/adr/0041-one-flower-at-a-time.md.
    Target: SQL Server 2025. Forward-only.

    No existing row is changed. Pods from before this keep their seeds and have no flower.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- The flower's number among the plant's own in its flowering, or among those on its mutated branch, counted from 0.
ALTER TABLE dbo.pollination ADD
    head_number smallint NULL CONSTRAINT ck_pollination_head_number CHECK (head_number >= 0);
GO

-- A flower bears one pod.
CREATE UNIQUE INDEX uq_pollination_head ON dbo.pollination (plant_id, flowering, branch_key, head_number)
    WHERE pod_number IS NOT NULL AND head_number IS NOT NULL;
GO
