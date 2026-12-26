/*
    0018_pods_and_seeds.sql
    Pollination, pods and bred seeds, crosses and their names, and which plant came from which. A guess about the colour of the flowers.
    Source: docs/spec/phase-3.md (F14, F16 to F24), docs/adr/0036-pollen-and-seeds.md.
    Target: SQL Server 2025. Forward-only.

    Nothing about how a plant lives is changed, and no value in an existing row. The program gives plants that reached their seeding stage
    before this their pod when it starts (F23), because a seed's genes are worked out by the plant core.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.pollination_way
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_pollination_way PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_pollination_way_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.pollination_way (code, name, sort_order, description) VALUES
    ('by_hand',   N'By hand',   10, N'The gardener put the pollen on a flower.'),
    ('by_itself', N'By itself', 20, N'The plant had no pod when its flowers ended, so it used its own pollen.');
GO

-- Every seed of the same two kinds of parent, either way round, belongs to one cross with one name (F24). A parent is a founder's kind or
-- another cross. Plants bred within a cross still belong to it.
CREATE TABLE dbo.bred_cross
(
    bred_cross_id      bigint             NOT NULL IDENTITY(1, 1),
    public_id          uniqueidentifier   NOT NULL CONSTRAINT df_bred_cross_public_id DEFAULT (NEWID()),
    gardener_id        bigint             NOT NULL,
    seed_kind_code     varchar(32)        NULL,      -- the parents as they were the first time
    seed_cross_id      bigint             NULL,
    pollen_kind_code   varchar(32)        NULL,
    pollen_cross_id    bigint             NULL,
    made_up_name       nvarchar(40)       NOT NULL,
    name               nvarchar(40)       NOT NULL,  -- the made-up one until the gardener gives it another
    -- The same two parents have the same two keys, whichever bore the seed.
    lower_parent AS CAST(IIF(ISNULL(seed_kind_code, CONCAT('#', seed_cross_id)) < ISNULL(pollen_kind_code, CONCAT('#', pollen_cross_id)),
        ISNULL(seed_kind_code, CONCAT('#', seed_cross_id)), ISNULL(pollen_kind_code, CONCAT('#', pollen_cross_id))) AS varchar(32)) PERSISTED NOT NULL,
    higher_parent AS CAST(IIF(ISNULL(seed_kind_code, CONCAT('#', seed_cross_id)) < ISNULL(pollen_kind_code, CONCAT('#', pollen_cross_id)),
        ISNULL(pollen_kind_code, CONCAT('#', pollen_cross_id)), ISNULL(seed_kind_code, CONCAT('#', seed_cross_id))) AS varchar(32)) PERSISTED NOT NULL,

    CONSTRAINT pk_bred_cross PRIMARY KEY CLUSTERED (bred_cross_id),
    CONSTRAINT uq_bred_cross_public_id UNIQUE (public_id),
    CONSTRAINT uq_bred_cross_parents UNIQUE (gardener_id, lower_parent, higher_parent),
    CONSTRAINT uq_bred_cross_name UNIQUE (gardener_id, name),
    CONSTRAINT uq_bred_cross_made_up_name UNIQUE (gardener_id, made_up_name),
    CONSTRAINT fk_bred_cross_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_bred_cross_seed_kind FOREIGN KEY (seed_kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_bred_cross_seed_cross FOREIGN KEY (seed_cross_id) REFERENCES dbo.bred_cross (bred_cross_id),
    CONSTRAINT fk_bred_cross_pollen_kind FOREIGN KEY (pollen_kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_bred_cross_pollen_cross FOREIGN KEY (pollen_cross_id) REFERENCES dbo.bred_cross (bred_cross_id),
    CONSTRAINT ck_bred_cross_seed CHECK (IIF(seed_kind_code IS NULL, 0, 1) + IIF(seed_cross_id IS NULL, 0, 1) = 1),
    CONSTRAINT ck_bred_cross_pollen CHECK (IIF(pollen_kind_code IS NULL, 0, 1) + IIF(pollen_cross_id IS NULL, 0, 1) = 1),
    CONSTRAINT ck_bred_cross_two_parents CHECK (lower_parent <> higher_parent),
    CONSTRAINT ck_bred_cross_name CHECK (DATALENGTH(name) > 0 AND DATALENGTH(name) = DATALENGTH(TRIM(name)))
);
GO

-- Pollen that reached a flower. With a pod_number it became a pod, which holds three seeds. Without one the plant rejected its own pollen.
CREATE TABLE dbo.pollination
(
    pollination_id     bigint             NOT NULL IDENTITY(1, 1),
    public_id          uniqueidentifier   NOT NULL CONSTRAINT df_pollination_public_id DEFAULT (NEWID()),
    plant_id           bigint             NOT NULL,  -- bears the pod
    branch_key         varchar(32)        NULL,      -- its mutated branch, if the flower is on it
    pollen_plant_id    bigint             NOT NULL,
    pollen_branch_key  varchar(32)        NULL,
    way_code           varchar(32)        NOT NULL,
    pollinated_at      datetimeoffset(3)  NOT NULL,
    pod_number         tinyint            NULL,
    generation         smallint           NOT NULL,  -- of the seeds: one more than the older parent's. A founder's seed is generation 0
    kind_code          varchar(32)        NULL,      -- what the seeds are: a founder's kind, or else a cross
    bred_cross_id      bigint             NULL,
    random_seed        bigint             NOT NULL,  -- settles the genes of the seeds (ADR 0036, Decision 2). Never sent out
    client_request_id  uniqueidentifier   NULL,

    CONSTRAINT pk_pollination PRIMARY KEY CLUSTERED (pollination_id),
    CONSTRAINT uq_pollination_public_id UNIQUE (public_id),
    CONSTRAINT fk_pollination_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_pollination_branch FOREIGN KEY (plant_id, branch_key) REFERENCES dbo.plant_sport (plant_id, branch_key),
    CONSTRAINT fk_pollination_pollen_plant FOREIGN KEY (pollen_plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_pollination_pollen_branch FOREIGN KEY (pollen_plant_id, pollen_branch_key) REFERENCES dbo.plant_sport (plant_id, branch_key),
    CONSTRAINT fk_pollination_way FOREIGN KEY (way_code) REFERENCES dbo.pollination_way (code),
    CONSTRAINT fk_pollination_kind FOREIGN KEY (kind_code) REFERENCES dbo.founder (code),
    CONSTRAINT fk_pollination_cross FOREIGN KEY (bred_cross_id) REFERENCES dbo.bred_cross (bred_cross_id),
    CONSTRAINT ck_pollination_kind CHECK (IIF(kind_code IS NULL, 0, 1) + IIF(bred_cross_id IS NULL, 0, 1) = 1),
    CONSTRAINT ck_pollination_pod_number CHECK (pod_number BETWEEN 1 AND 4 OR (pod_number IS NULL AND pollen_plant_id = plant_id)),
    CONSTRAINT ck_pollination_by_itself CHECK (way_code <> 'by_itself' OR pollen_plant_id = plant_id),
    CONSTRAINT ck_pollination_generation CHECK (generation > 0),
    CONSTRAINT ck_pollination_pollinated_at_utc CHECK (DATEPART(TZOFFSET, pollinated_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_pollination_pod ON dbo.pollination (plant_id, pod_number) WHERE pod_number IS NOT NULL;
CREATE UNIQUE INDEX uq_pollination_client_request ON dbo.pollination (plant_id, client_request_id) WHERE client_request_id IS NOT NULL;
CREATE INDEX ix_pollination_pollen_plant ON dbo.pollination (pollen_plant_id);
CREATE INDEX ix_pollination_cross ON dbo.pollination (bred_cross_id) WHERE bred_cross_id IS NOT NULL;
GO

CREATE TRIGGER dbo.trg_pollination_immutable ON dbo.pollination
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51060, 'pollination rows are immutable (ADR 0036).', 1;
END;
GO

-- A seed the gardener kept. It is in the drawer until it is sown.
CREATE TABLE dbo.bred_seed
(
    bred_seed_id    bigint             NOT NULL IDENTITY(1, 1),
    pollination_id  bigint             NOT NULL,
    seed_number     tinyint            NOT NULL,  -- which of the three in the pod
    genome_id       bigint             NOT NULL,
    kept_at         datetimeoffset(3)  NOT NULL,
    plant_id        bigint             NULL,      -- what became of it

    CONSTRAINT pk_bred_seed PRIMARY KEY CLUSTERED (bred_seed_id),
    CONSTRAINT uq_bred_seed_number UNIQUE (pollination_id, seed_number),
    CONSTRAINT fk_bred_seed_pollination FOREIGN KEY (pollination_id) REFERENCES dbo.pollination (pollination_id),
    CONSTRAINT fk_bred_seed_genome FOREIGN KEY (genome_id) REFERENCES dbo.genome (genome_id),
    CONSTRAINT fk_bred_seed_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_bred_seed_number CHECK (seed_number BETWEEN 1 AND 3),
    CONSTRAINT ck_bred_seed_kept_at_utc CHECK (DATEPART(TZOFFSET, kept_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_bred_seed_plant ON dbo.bred_seed (plant_id) WHERE plant_id IS NOT NULL;
GO

-- The pod a plant came from, or null for one from the seed shelf. bred_seed says it too, but from here a plant is read with its own row
-- locked and nothing else's.
ALTER TABLE dbo.plant ADD
    pollination_id bigint NULL CONSTRAINT fk_plant_pollination FOREIGN KEY REFERENCES dbo.pollination (pollination_id);
GO

CREATE TABLE dbo.flower_colour
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_flower_colour PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_flower_colour_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.flower_colour (code, name, sort_order, description) VALUES
    ('red',    N'Red',    10, N'Red petals.'),
    ('yellow', N'Yellow', 20, N'Yellow petals.'),
    ('white',  N'White',  30, N'White petals.');
GO

INSERT dbo.guess_kind (code, name, sort_order, description) VALUES
    ('flower_colour', N'Flower colour', 40, N'The colour of the flowers. Only asked about a plant that was bred.');
GO

ALTER TABLE dbo.plant_guess ADD
    guessed_colour varchar(32) NULL CONSTRAINT fk_plant_guess_colour FOREIGN KEY REFERENCES dbo.flower_colour (code);
ALTER TABLE dbo.plant_guess DROP CONSTRAINT ck_plant_guess_value;
GO
ALTER TABLE dbo.plant_guess ADD CONSTRAINT ck_plant_guess_value CHECK (
    (kind_code = 'first_flower' AND guessed_date IS NOT NULL AND guessed_number IS NULL AND guessed_colour IS NULL)
    OR (kind_code = 'flower_colour' AND guessed_date IS NULL AND guessed_number IS NULL AND guessed_colour IS NOT NULL)
    OR (kind_code IN ('greatest_height', 'days_lived') AND guessed_date IS NULL AND guessed_number > 0 AND guessed_number IS NOT NULL AND guessed_colour IS NULL));
GO

COMMIT TRANSACTION;
GO
