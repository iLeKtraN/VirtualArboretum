/*
    0016_seed_drawer.sql
    The seasonal seeds a gardener has taken, and a notice when a new one is on the shelf.
    Source: docs/spec/phase-2.md (R25 to R30), docs/adr/0033-seed-shelf-and-drawer.md.
    Target: SQL Server 2025. Forward-only.

    What is on the shelf when, and the Latin names, are in shelf/seed-shelf.json and not in the database.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

-- One row for each seed taken. It is in the drawer until it is planted, however long that takes.
CREATE TABLE dbo.taken_seed
(
    taken_seed_id  bigint             NOT NULL IDENTITY(1, 1),
    gardener_id    bigint             NOT NULL,
    founder_code   varchar(32)        NOT NULL,
    season_start   date               NOT NULL,  -- when its season began where the gardener was, so that it can be taken once a season
    taken_at       datetimeoffset(3)  NOT NULL,
    plant_id       bigint             NULL,      -- what became of it, or null while it is in the drawer
    CONSTRAINT pk_taken_seed PRIMARY KEY CLUSTERED (taken_seed_id),
    CONSTRAINT uq_taken_seed_once_a_season UNIQUE (gardener_id, founder_code, season_start),
    CONSTRAINT fk_taken_seed_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_taken_seed_founder FOREIGN KEY (founder_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_taken_seed_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_taken_seed_taken_at_utc CHECK (DATEPART(TZOFFSET, taken_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_taken_seed_plant ON dbo.taken_seed (plant_id) WHERE plant_id IS NOT NULL;
GO

INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('seeds', N'Seeds', 50, N'What is new on the seed shelf.');
GO

INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('new_seed', N'New seed', 150, N'The seed of a new season is on the shelf.', 'seeds', 'info');
GO

COMMIT TRANSACTION;
GO
