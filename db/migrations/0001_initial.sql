/*
    0001_initial.sql
    One-plant persistence schema (Phase 1). Source: docs/adr/0005-one-plant-persistence-schema.md (accepted 2026-12-09).
    Target: SQL Server 2025 (native json type). Forward-only.

    Run with sqlcmd and stop on the first error, so a failed batch never leaves later batches running:
        sqlcmd -S <server> -d <database> -b -i db/migrations/0001_initial.sql

    Conventions (ADR 0005):
      - snake_case, singular table names, schema dbo.
      - All datetimeoffset values are UTC (offset +00:00), enforced by check constraints.
      - care_event, plant_event and plant_sport are append-only: triggers reject UPDATE and DELETE.
      - genome rows are immutable values identified by SHA-256 of the canonical string: trigger rejects UPDATE and DELETE.
      - Codes (stage, care action, event kind) have no check constraints while SPEC A6/G4 are open; the core owns them.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;  -- required for filtered indexes; sqlcmd defaults it OFF unless run with -I
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

/* ---------------------------------------------------------------- gardener */
CREATE TABLE dbo.gardener
(
    gardener_id     bigint IDENTITY(1, 1) NOT NULL,
    display_name    nvarchar(100)         NOT NULL,
    created_at      datetimeoffset(3)     NOT NULL CONSTRAINT df_gardener_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),

    CONSTRAINT pk_gardener PRIMARY KEY CLUSTERED (gardener_id),
    CONSTRAINT ck_gardener_created_at_utc CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO

/* ---------------------------------------------------------------- genome (immutable) */
CREATE TABLE dbo.genome
(
    genome_id       bigint IDENTITY(1, 1) NOT NULL,
    hash            binary(32)            NOT NULL,  -- SHA-256 of the canonical sequence, format version included
    format_version  smallint              NOT NULL,  -- e.g. 1 for VA1
    sequence        nvarchar(max)         NOT NULL,  -- canonical readable diploid locus strings (ADR 0003)
    created_at      datetimeoffset(3)     NOT NULL CONSTRAINT df_genome_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),

    CONSTRAINT pk_genome PRIMARY KEY CLUSTERED (genome_id),
    CONSTRAINT uq_genome_hash UNIQUE (hash),
    CONSTRAINT ck_genome_format_version CHECK (format_version > 0),
    CONSTRAINT ck_genome_created_at_utc CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO

/* ---------------------------------------------------------------- plant */
CREATE TABLE dbo.plant
(
    plant_id              bigint IDENTITY(1, 1) NOT NULL,
    public_id             uniqueidentifier      NOT NULL CONSTRAINT df_plant_public_id DEFAULT (NEWID()),
    gardener_id           bigint                NOT NULL,
    genome_id             bigint                NOT NULL,  -- germline genome
    random_seed           bigint                NOT NULL,  -- random source = seed + step index (ADR 0001)
    planted_at            datetimeoffset(3)     NOT NULL,  -- world time

    stage                 varchar(32)           NOT NULL,
    is_alive              bit                   NOT NULL,
    biological_age_s      float                 NOT NULL,  -- accumulated biological seconds (ADR 0002)
    state_as_of           datetimeoffset(3)     NOT NULL,  -- grid-aligned checkpoint, world time (ADR 0001)
    state_format_version  smallint              NOT NULL,
    state                 json                  NOT NULL,  -- core-owned values (health, hydration, nutrients, ...)

    next_event_at         datetimeoffset(3)     NULL,      -- predicted next notable event (ADR 0001)
    next_event_kind       varchar(32)           NULL,
    has_sport             bit                   NOT NULL CONSTRAINT df_plant_has_sport DEFAULT (0),

    rules_version         varchar(32)           NOT NULL,  -- core + gene catalogue version used for this checkpoint
    compression_factor    float                 NOT NULL,  -- global factor in effect for this checkpoint

    row_version           rowversion            NOT NULL,
    created_at            datetimeoffset(3)     NOT NULL CONSTRAINT df_plant_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),

    CONSTRAINT pk_plant PRIMARY KEY CLUSTERED (plant_id),
    CONSTRAINT uq_plant_public_id UNIQUE (public_id),
    CONSTRAINT fk_plant_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_plant_genome   FOREIGN KEY (genome_id)   REFERENCES dbo.genome (genome_id),
    CONSTRAINT ck_plant_biological_age CHECK (biological_age_s >= 0),
    CONSTRAINT ck_plant_compression_factor CHECK (compression_factor > 0),
    CONSTRAINT ck_plant_state_format_version CHECK (state_format_version > 0),
    CONSTRAINT ck_plant_state_after_planting CHECK (state_as_of >= planted_at),
    CONSTRAINT ck_plant_next_event_pair CHECK ((next_event_at IS NULL AND next_event_kind IS NULL) OR (next_event_at IS NOT NULL AND next_event_kind IS NOT NULL)),
    CONSTRAINT ck_plant_planted_at_utc  CHECK (DATEPART(TZOFFSET, planted_at) = 0),
    CONSTRAINT ck_plant_state_as_of_utc CHECK (DATEPART(TZOFFSET, state_as_of) = 0),
    CONSTRAINT ck_plant_next_event_utc  CHECK (next_event_at IS NULL OR DATEPART(TZOFFSET, next_event_at) = 0),
    CONSTRAINT ck_plant_created_at_utc  CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO

CREATE INDEX ix_plant_gardener ON dbo.plant (gardener_id);
GO

-- The notice job's query: living plants whose predicted event is due.
CREATE INDEX ix_plant_next_event_due ON dbo.plant (next_event_at)
    INCLUDE (next_event_kind)
    WHERE next_event_at IS NOT NULL AND is_alive = 1;
GO

/* ---------------------------------------------------------------- plant_sport (append-only) */
CREATE TABLE dbo.plant_sport
(
    plant_sport_id  bigint IDENTITY(1, 1) NOT NULL,
    plant_id        bigint                NOT NULL,
    branch_key      varchar(32)           NOT NULL,  -- which branch; meaning set by rendering (SPEC G5)
    genome_id       bigint                NOT NULL,  -- the branch's mutated genome
    arose_at        datetimeoffset(3)     NOT NULL,  -- world time

    CONSTRAINT pk_plant_sport PRIMARY KEY CLUSTERED (plant_sport_id),
    CONSTRAINT fk_plant_sport_plant  FOREIGN KEY (plant_id)  REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_plant_sport_genome FOREIGN KEY (genome_id) REFERENCES dbo.genome (genome_id),
    CONSTRAINT uq_plant_sport_branch UNIQUE (plant_id, branch_key),
    CONSTRAINT ck_plant_sport_arose_at_utc CHECK (DATEPART(TZOFFSET, arose_at) = 0)
);
GO

/* ---------------------------------------------------------------- care_event (append-only) */
CREATE TABLE dbo.care_event
(
    care_event_id      bigint IDENTITY(1, 1) NOT NULL,
    plant_id           bigint                NOT NULL,
    action             varchar(32)           NOT NULL,  -- care action code (SPEC §4, G4 open)
    parameters         json                  NULL,
    occurred_at        datetimeoffset(3)     NOT NULL,  -- world time the server received the action
    recorded_at        datetimeoffset(3)     NOT NULL CONSTRAINT df_care_event_recorded_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    client_request_id  uniqueidentifier      NULL,      -- idempotency key for retried requests

    CONSTRAINT pk_care_event PRIMARY KEY CLUSTERED (care_event_id),
    CONSTRAINT fk_care_event_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_care_event_occurred_at_utc CHECK (DATEPART(TZOFFSET, occurred_at) = 0),
    CONSTRAINT ck_care_event_recorded_at_utc CHECK (DATEPART(TZOFFSET, recorded_at) = 0)
);
GO

-- Catch-up reads a plant's care events in world-time order.
CREATE INDEX ix_care_event_plant_occurred ON dbo.care_event (plant_id, occurred_at, care_event_id);
GO

CREATE UNIQUE INDEX uq_care_event_client_request ON dbo.care_event (plant_id, client_request_id)
    WHERE client_request_id IS NOT NULL;
GO

/* ---------------------------------------------------------------- plant_event (append-only) */
CREATE TABLE dbo.plant_event
(
    plant_event_id  bigint IDENTITY(1, 1) NOT NULL,
    plant_id        bigint                NOT NULL,
    kind            varchar(32)           NOT NULL,  -- stage_changed, trait_discovered, sport_arose, wilted, recovered, died, ...
    detail          json                  NULL,
    occurred_at     datetimeoffset(3)     NOT NULL,  -- grid-aligned world time; written only when a catch-up is saved

    CONSTRAINT pk_plant_event PRIMARY KEY CLUSTERED (plant_event_id),
    CONSTRAINT fk_plant_event_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT ck_plant_event_occurred_at_utc CHECK (DATEPART(TZOFFSET, occurred_at) = 0)
);
GO

CREATE INDEX ix_plant_event_plant_occurred ON dbo.plant_event (plant_id, occurred_at);
GO

/* ---------------------------------------------------------------- immutability triggers */
CREATE TRIGGER dbo.trg_genome_immutable ON dbo.genome
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51000, 'genome rows are immutable (ADR 0005).', 1;
END;
GO

CREATE TRIGGER dbo.trg_plant_sport_append_only ON dbo.plant_sport
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51001, 'plant_sport is append-only (ADR 0005).', 1;
END;
GO

CREATE TRIGGER dbo.trg_care_event_append_only ON dbo.care_event
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51002, 'care_event is append-only (ADR 0001, ADR 0005).', 1;
END;
GO

CREATE TRIGGER dbo.trg_plant_event_append_only ON dbo.plant_event
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51003, 'plant_event is append-only (ADR 0005).', 1;
END;
GO

COMMIT TRANSACTION;
GO
