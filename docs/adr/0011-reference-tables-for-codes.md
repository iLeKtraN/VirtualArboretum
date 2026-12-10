# 0011. Life stages and care actions as reference tables

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin)

Amends ADR 0010 Decision 7 (check constraint on `plant.stage`), because Colin wants the stages visible as data: rows that can be listed and joined in queries (2026-12-10).

## Context

Migration 0002 added three check constraints: `ck_plant_stage`, `ck_care_event_action` and `ck_plant_dead_no_next_event`. The last one is not affected here and stays unchanged. The tables are empty; no code has written plants yet.

Settled and not reopened:

- The six stage codes `seed`, `seedling`, `vegetative`, `flowering`, `seeding`, `senescent` (ADR 0010).
- The three care actions `water`, `feed`, `prune` (ADR 0008).
- Stage shares and transition rules live in the catalogue and the core (ADR 0010).

The question is only where the list of codes is held and how the database enforces it.

## Decision 1: how stage codes are held

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Keep the check constraint | No change | No migration | The codes can't be listed or joined in a query; they exist only inside a constraint definition |
| **B. Reference table `life_stage` with a foreign key (recommended, chosen)** | `life_stage (code, name, sort_order, description)` seeded by migration; `plant.stage` gets a foreign key to `life_stage.code`; `ck_plant_stage` dropped | The stages are visible rows, still enforced by the database. Natural key, so `plant.stage` and every query on it stay unchanged | One more table, seeded by migration |
| C. Reference table without a foreign key | Table for display only; check constraint kept | Listable | Two copies of the list that can drift apart |

Smaller choices with 1B:

- **Key:** natural key `code varchar(32)`, matching `plant.stage`. No surrogate id.
- **Contents:** the table holds display and order only (name, sort order, description). Stage shares and rules stay in the catalogue and the core.
- **Change control:** rows change only by migration. The foreign key stops renaming or deleting a code that plants use. No immutability trigger.
- **Core independence:** the core keeps its own code type and never reads the table during catch-up (the plant core depends only on the environment port).
- **Drift check:** when the host exists, a startup check compares the core's codes with the table's rows and fails fast on a mismatch.
- **Sort order gaps (amended 2026-12-10, Colin):** `sort_order` uses steps of 10 in every lookup table, so a new row slots in between (for example 25) with a one-row insert. Applied to existing rows by migration 0004.

## Decision 2: care action codes

| Option | For | Against |
| --- | --- | --- |
| **A. Reference table `care_action` with a foreign key from `care_event.action`, same pattern as Decision 1 (chosen)** | One pattern for both code lists; listable and joinable | One more table |
| B. Keep `ck_care_event_action` | No change | Inconsistent with Decision 1 |

`plant_event.kind` and `plant.next_event_kind` stay open (no table, no constraint), because hidden traits keep adding kinds.

## Decision 3: permission to create the foreign keys

Creating a foreign key needs `REFERENCES` permission on the referenced table. The migration runner's login `Claude.ai` has `db_ddladmin`, which may not include it.

| Option | For | Against |
| --- | --- | --- |
| **A. Check first; only if missing, `GRANT REFERENCES ON SCHEMA::dbo TO [Claude.ai]` (chosen)** | Smallest grant that lets the runner create foreign keys in `dbo`; recorded in `DEPLOYMENT.md` | One more permission to remember when the environment is rebuilt |
| B. Run 0003 as `sa` | No grant | Bypasses the runner's normal login; the next foreign key needs the same exception |
| C. Add the login to `db_owner` | Never blocked again | Far broader than Colin chose |

Checked 2026-12-10 before applying 0003: `Claude.ai` already had `REFERENCES` on schema `dbo` and on `dbo.plant` (`HAS_PERMS_BY_NAME` returned 1 for both), so no grant was made.

## One-person test

Pass. Two small tables seeded by one migration, no jobs, no services, no new dependencies.

## Decision

**Accepted by Colin, 2026-12-10: 1B, 2A, 3A.**

### Migration `0003_reference_codes.sql`

```sql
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
```

## Consequences

- `db/migrations/0003_reference_codes.sql` written and applied with the runner, journaled in `dbo.schema_version`.
- ADR 0010 Decision 7 marked amended by this ADR.
- `SPEC.md` §3.3 and §8 name the tables; spec patch version bump.
- `CHANGELOG.md`, `HANDOFF.md` and `DEPLOYMENT.md` updated (`DEPLOYMENT.md` records the `REFERENCES` permission).
- A new stage or care action is one migration inserting a row, plus its ADR.
- `db/migrations/0004_sort_order_gaps.sql` renumbers existing `sort_order` values in `life_stage` (10 to 60) and `care_action` (10 to 30) to steps of 10.
