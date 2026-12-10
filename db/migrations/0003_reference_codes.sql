/*
    0003_reference_codes.sql
    Life stages and care actions as reference tables. Source: docs/adr/0011-reference-tables-for-codes.md
    (accepted 2026-12-10, amends ADR 0010 Decision 7). Target: SQL Server 2025. Forward-only.
    Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006). Rows change only by migration.
    Needs REFERENCES on dbo for the runner's login (ADR 0011 Decision 3).
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.life_stage
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   tinyint        NOT NULL,
    description  nvarchar(400)  NOT NULL,

    CONSTRAINT pk_life_stage PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_life_stage_sort_order UNIQUE (sort_order)
);
GO

INSERT dbo.life_stage (code, name, sort_order, description) VALUES
    ('seed',       N'Seed',       1, N'Sown and waiting to germinate. Ends when it sprouts.'),
    ('seedling',   N'Seedling',   2, N'Sprouted, with its first small leaves.'),
    ('vegetative', N'Vegetative', 3, N'Growing leaves and stems before flowering. Shrubs and trees rest here between flowering cycles.'),
    ('flowering',  N'Flowering',  4, N'In flower. Deadheading spent flowers makes it last longer; some plants rebloom.'),
    ('seeding',    N'Seeding',    5, N'Setting and ripening seed; pods form here.'),
    ('senescent',  N'Senescent',  6, N'Old age, winding down before it dies.');
GO

CREATE TABLE dbo.care_action
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   tinyint        NOT NULL,
    description  nvarchar(400)  NOT NULL,

    CONSTRAINT pk_care_action PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_care_action_sort_order UNIQUE (sort_order)
);
GO

INSERT dbo.care_action (code, name, sort_order, description) VALUES
    ('water', N'Water', 1, N'Fills hydration to full. Watering a moist plant waterlogs it.'),
    ('feed',  N'Feed',  2, N'Raises nutrients by about 0.6. Feeding past full burns the roots.'),
    ('prune', N'Prune', 3, N'Removes spent flowers or damaged growth, or a chosen branch. Cutting healthy growth stresses the plant.');
GO

ALTER TABLE dbo.plant DROP CONSTRAINT ck_plant_stage;
GO
ALTER TABLE dbo.plant WITH CHECK ADD CONSTRAINT fk_plant_life_stage
    FOREIGN KEY (stage) REFERENCES dbo.life_stage (code);
GO

ALTER TABLE dbo.care_event DROP CONSTRAINT ck_care_event_action;
GO
ALTER TABLE dbo.care_event WITH CHECK ADD CONSTRAINT fk_care_event_care_action
    FOREIGN KEY (action) REFERENCES dbo.care_action (code);
GO

COMMIT TRANSACTION;
GO
