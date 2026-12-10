/*
    0008_notices.sql
    Notices: channels, levels, categories, kinds, scopes and delivery statuses as lookup tables; gardener email,
    push subscriptions, subscription rules, notices and deliveries. Source: docs/adr/0016-notices.md (accepted 2026-12-10).
    Target: SQL Server 2025. Forward-only. Applied by src/VirtualArboretum.Migrations (DbUp, ADR 0006).
    Lookup rows change only by migration; sort_order in steps of 10 (ADR 0011). notice_level.sort_order is also its rank.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

/* ---------------------------------------------------------------- lookups */
CREATE TABLE dbo.notice_level
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,  -- also the rank: higher is more urgent
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_notice_level PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_notice_level_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.notice_level (code, name, sort_order, description) VALUES
    ('info',      N'Info',      10, N'Good to know; nothing to do.'),
    ('notable',   N'Notable',   20, N'Worth a look when convenient.'),
    ('important', N'Important', 30, N'Needs attention soon.'),
    ('urgent',    N'Urgent',    40, N'Act now or the plant suffers lasting harm.');
GO

CREATE TABLE dbo.notice_channel
(
    code                    varchar(32)    NOT NULL,
    name                    nvarchar(50)   NOT NULL,
    sort_order              smallint       NOT NULL,
    description             nvarchar(400)  NOT NULL,
    default_min_level_code  varchar(32)    NOT NULL,  -- used when no subscription rule matches
    CONSTRAINT pk_notice_channel PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_notice_channel_sort_order UNIQUE (sort_order),
    CONSTRAINT fk_notice_channel_default_level FOREIGN KEY (default_min_level_code) REFERENCES dbo.notice_level (code)
);
GO
INSERT dbo.notice_channel (code, name, sort_order, description, default_min_level_code) VALUES
    ('in_app',   N'In the app',   10, N'Shown in the notice list inside the app.',                    'info'),
    ('web_push', N'Device push',  20, N'Pushed to a browser or installed web app on a device.',       'important'),
    ('email',    N'Email',        30, N'Sent to the gardener''s verified email address.',             'urgent');
GO

CREATE TABLE dbo.notice_category
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_notice_category PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_notice_category_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.notice_category (code, name, sort_order, description) VALUES
    ('care',      N'Care',        10, N'Water, food and health: what the plant needs from you.'),
    ('growth',    N'Growth',      20, N'Stages, dormancy and revival.'),
    ('discovery', N'Discoveries', 30, N'Rare traits and sports appearing.');
GO

CREATE TABLE dbo.notice_kind
(
    code           varchar(32)    NOT NULL,
    name           nvarchar(50)   NOT NULL,
    sort_order     smallint       NOT NULL,
    description    nvarchar(400)  NOT NULL,
    category_code  varchar(32)    NOT NULL,
    level_code     varchar(32)    NOT NULL,
    CONSTRAINT pk_notice_kind PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_notice_kind_sort_order UNIQUE (sort_order),
    CONSTRAINT fk_notice_kind_category FOREIGN KEY (category_code) REFERENCES dbo.notice_category (code),
    CONSTRAINT fk_notice_kind_level    FOREIGN KEY (level_code)    REFERENCES dbo.notice_level (code)
);
GO
INSERT dbo.notice_kind (code, name, sort_order, description, category_code, level_code) VALUES
    ('needs_water',      N'Needs water',      10,  N'The plant has reached the point where it needs watering.',  'care',      'important'),
    ('needs_food',       N'Needs food',       20,  N'The plant has used up most of its nutrients.',              'care',      'notable'),
    ('stressed',         N'Stressed',         30,  N'Unmet needs have started to stress the plant.',             'care',      'notable'),
    ('wilting',          N'Wilting',          40,  N'The plant is wilting and has stopped developing.',          'care',      'important'),
    ('dying',            N'Dying',            50,  N'The plant is dying and will be lost without care.',         'care',      'urgent'),
    ('recovered',        N'Recovered',        60,  N'The plant has recovered.',                                  'care',      'info'),
    ('died',             N'Died',             70,  N'The plant has died.',                                       'care',      'important'),
    ('stage_changed',    N'New stage',        80,  N'The plant has moved to a new life stage.',                  'growth',    'notable'),
    ('dormant',          N'Dormant',          90,  N'The plant has gone dormant.',                               'growth',    'notable'),
    ('revived',          N'Revived',          100, N'The plant has woken from dormancy.',                        'growth',    'info'),
    ('trait_discovered', N'Trait discovered', 110, N'A hidden trait has shown itself.',                          'discovery', 'important'),
    ('sport_arose',      N'Sport appeared',   120, N'A branch has mutated into a sport.',                        'discovery', 'important');
GO

CREATE TABLE dbo.notice_scope
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_notice_scope PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_notice_scope_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.notice_scope (code, name, sort_order, description) VALUES
    ('own_plants', N'All my plants', 10, N'Every plant the gardener owns.'),
    ('plant',      N'One plant',     20, N'A single plant.');
GO

CREATE TABLE dbo.delivery_status
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_delivery_status PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_delivery_status_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.delivery_status (code, name, sort_order, description) VALUES
    ('pending',   N'Pending',   10, N'Waiting to be sent or retried.'),
    ('sent',      N'Sent',      20, N'Accepted by the email relay or push service.'),
    ('failed',    N'Failed',    30, N'Gave up after the last retry, or the address or device is gone.'),
    ('cancelled', N'Cancelled', 40, N'No longer needed, for example the plant was watered first.');
GO

/* ---------------------------------------------------------------- where to reach a gardener */
CREATE TABLE dbo.gardener_email
(
    gardener_id   bigint             NOT NULL,
    address       nvarchar(254)      NOT NULL,
    verified_at   datetimeoffset(3)  NULL,      -- email is sent only when set (verification flow: auth design)
    created_at    datetimeoffset(3)  NOT NULL CONSTRAINT df_gardener_email_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    CONSTRAINT pk_gardener_email PRIMARY KEY CLUSTERED (gardener_id),
    CONSTRAINT uq_gardener_email_address UNIQUE (address),
    CONSTRAINT fk_gardener_email_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_gardener_email_verified_at_utc CHECK (verified_at IS NULL OR DATEPART(TZOFFSET, verified_at) = 0),
    CONSTRAINT ck_gardener_email_created_at_utc  CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO

CREATE TABLE dbo.push_subscription
(
    push_subscription_id  bigint IDENTITY(1, 1) NOT NULL,
    gardener_id           bigint             NOT NULL,
    endpoint              nvarchar(2048)     NOT NULL,  -- push service URL from the browser
    endpoint_hash         AS CAST(HASHBYTES('SHA2_256', endpoint) AS binary(32)) PERSISTED,
    p256dh                varchar(128)       NOT NULL,  -- browser's public key (base64url)
    auth                  varchar(64)        NOT NULL,  -- browser's auth secret (base64url)
    device_label          nvarchar(100)      NULL,      -- e.g. "Pixel, Chrome", shown in settings
    created_at            datetimeoffset(3)  NOT NULL CONSTRAINT df_push_subscription_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    last_success_at       datetimeoffset(3)  NULL,
    revoked_at            datetimeoffset(3)  NULL,      -- set on 404/410 from the push service or when the gardener removes it
    CONSTRAINT pk_push_subscription PRIMARY KEY CLUSTERED (push_subscription_id),
    CONSTRAINT uq_push_subscription_endpoint UNIQUE (endpoint_hash),
    CONSTRAINT fk_push_subscription_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_push_subscription_created_at_utc CHECK (DATEPART(TZOFFSET, created_at) = 0),
    CONSTRAINT ck_push_subscription_success_utc    CHECK (last_success_at IS NULL OR DATEPART(TZOFFSET, last_success_at) = 0),
    CONSTRAINT ck_push_subscription_revoked_utc    CHECK (revoked_at IS NULL OR DATEPART(TZOFFSET, revoked_at) = 0)
);
GO
CREATE INDEX ix_push_subscription_active ON dbo.push_subscription (gardener_id) WHERE revoked_at IS NULL;
GO

/* ---------------------------------------------------------------- what a gardener wants (Decision 4) */
CREATE TABLE dbo.notice_subscription
(
    notice_subscription_id  bigint IDENTITY(1, 1) NOT NULL,
    gardener_id             bigint             NOT NULL,
    channel_code            varchar(32)        NOT NULL,
    scope_code              varchar(32)        NOT NULL,
    plant_id                bigint             NULL,      -- set only for scope 'plant'
    category_code           varchar(32)        NULL,      -- target: a category, or
    kind_code               varchar(32)        NULL,      -- a single kind, or neither (all)
    min_level_code          varchar(32)        NOT NULL,
    is_enabled              bit                NOT NULL,
    created_at              datetimeoffset(3)  NOT NULL CONSTRAINT df_notice_subscription_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    updated_at              datetimeoffset(3)  NOT NULL CONSTRAINT df_notice_subscription_updated_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    CONSTRAINT pk_notice_subscription PRIMARY KEY CLUSTERED (notice_subscription_id),
    CONSTRAINT fk_notice_subscription_gardener FOREIGN KEY (gardener_id)    REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_notice_subscription_channel  FOREIGN KEY (channel_code)   REFERENCES dbo.notice_channel (code),
    CONSTRAINT fk_notice_subscription_scope    FOREIGN KEY (scope_code)     REFERENCES dbo.notice_scope (code),
    CONSTRAINT fk_notice_subscription_plant    FOREIGN KEY (plant_id)       REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_notice_subscription_category FOREIGN KEY (category_code)  REFERENCES dbo.notice_category (code),
    CONSTRAINT fk_notice_subscription_kind     FOREIGN KEY (kind_code)      REFERENCES dbo.notice_kind (code),
    CONSTRAINT fk_notice_subscription_level    FOREIGN KEY (min_level_code) REFERENCES dbo.notice_level (code),
    CONSTRAINT ck_notice_subscription_scope_target CHECK ((scope_code = 'plant' AND plant_id IS NOT NULL) OR (scope_code <> 'plant' AND plant_id IS NULL)),
    CONSTRAINT ck_notice_subscription_one_target   CHECK (category_code IS NULL OR kind_code IS NULL),
    CONSTRAINT ck_notice_subscription_created_utc  CHECK (DATEPART(TZOFFSET, created_at) = 0),
    CONSTRAINT ck_notice_subscription_updated_utc  CHECK (DATEPART(TZOFFSET, updated_at) = 0)
);
GO
-- One rule per combination, so "most specific wins" never ties. A unique index treats NULLs as equal, which is what we want here.
CREATE UNIQUE INDEX uq_notice_subscription_rule
    ON dbo.notice_subscription (gardener_id, channel_code, scope_code, plant_id, category_code, kind_code);
GO

/* ---------------------------------------------------------------- notices (Decision 5) */
CREATE TABLE dbo.notice
(
    notice_id       bigint IDENTITY(1, 1) NOT NULL,
    public_id       uniqueidentifier   NOT NULL CONSTRAINT df_notice_public_id DEFAULT (NEWID()),
    gardener_id     bigint             NOT NULL,  -- recipient
    kind_code       varchar(32)        NOT NULL,
    level_code      varchar(32)        NOT NULL,  -- copied from the kind when written
    plant_id        bigint             NULL,
    plant_event_id  bigint             NULL,      -- source event, when there is one
    dedupe_key      varchar(100)       NOT NULL,  -- e.g. 'plant_event:123'; unique per recipient
    title           nvarchar(200)      NOT NULL,
    body            nvarchar(1000)     NOT NULL,
    occurred_at     datetimeoffset(3)  NOT NULL,  -- world time of the event
    created_at      datetimeoffset(3)  NOT NULL CONSTRAINT df_notice_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    in_app          bit                NOT NULL,  -- shown in the in-app list
    read_at         datetimeoffset(3)  NULL,
    dismissed_at    datetimeoffset(3)  NULL,
    CONSTRAINT pk_notice PRIMARY KEY CLUSTERED (notice_id),
    CONSTRAINT uq_notice_public_id UNIQUE (public_id),
    CONSTRAINT uq_notice_dedupe UNIQUE (gardener_id, dedupe_key),
    CONSTRAINT fk_notice_gardener    FOREIGN KEY (gardener_id)    REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT fk_notice_kind        FOREIGN KEY (kind_code)      REFERENCES dbo.notice_kind (code),
    CONSTRAINT fk_notice_level       FOREIGN KEY (level_code)     REFERENCES dbo.notice_level (code),
    CONSTRAINT fk_notice_plant       FOREIGN KEY (plant_id)       REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_notice_plant_event FOREIGN KEY (plant_event_id) REFERENCES dbo.plant_event (plant_event_id),
    CONSTRAINT ck_notice_occurred_at_utc  CHECK (DATEPART(TZOFFSET, occurred_at) = 0),
    CONSTRAINT ck_notice_created_at_utc   CHECK (DATEPART(TZOFFSET, created_at) = 0),
    CONSTRAINT ck_notice_read_at_utc      CHECK (read_at IS NULL OR DATEPART(TZOFFSET, read_at) = 0),
    CONSTRAINT ck_notice_dismissed_at_utc CHECK (dismissed_at IS NULL OR DATEPART(TZOFFSET, dismissed_at) = 0)
);
GO
-- The in-app list: a gardener's undismissed notices, newest first.
CREATE INDEX ix_notice_inbox ON dbo.notice (gardener_id, created_at DESC)
    INCLUDE (read_at)
    WHERE in_app = 1 AND dismissed_at IS NULL;
GO

CREATE TABLE dbo.notice_delivery
(
    notice_delivery_id    bigint IDENTITY(1, 1) NOT NULL,
    notice_id             bigint             NOT NULL,
    channel_code          varchar(32)        NOT NULL,  -- 'web_push' or 'email'; in-app needs no delivery
    push_subscription_id  bigint             NULL,      -- the device, for web_push
    status_code           varchar(32)        NOT NULL CONSTRAINT df_notice_delivery_status DEFAULT ('pending'),
    attempt_count         smallint           NOT NULL CONSTRAINT df_notice_delivery_attempts DEFAULT (0),
    next_attempt_at       datetimeoffset(3)  NULL,      -- set while pending
    last_attempt_at       datetimeoffset(3)  NULL,
    sent_at               datetimeoffset(3)  NULL,
    last_error            nvarchar(400)      NULL,
    created_at            datetimeoffset(3)  NOT NULL CONSTRAINT df_notice_delivery_created_at DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), 0)),
    CONSTRAINT pk_notice_delivery PRIMARY KEY CLUSTERED (notice_delivery_id),
    CONSTRAINT fk_notice_delivery_notice  FOREIGN KEY (notice_id)            REFERENCES dbo.notice (notice_id),
    CONSTRAINT fk_notice_delivery_channel FOREIGN KEY (channel_code)         REFERENCES dbo.notice_channel (code),
    CONSTRAINT fk_notice_delivery_push    FOREIGN KEY (push_subscription_id) REFERENCES dbo.push_subscription (push_subscription_id),
    CONSTRAINT fk_notice_delivery_status  FOREIGN KEY (status_code)          REFERENCES dbo.delivery_status (code),
    CONSTRAINT ck_notice_delivery_not_in_app  CHECK (channel_code <> 'in_app'),
    CONSTRAINT ck_notice_delivery_push_device CHECK ((channel_code = 'web_push' AND push_subscription_id IS NOT NULL) OR (channel_code <> 'web_push' AND push_subscription_id IS NULL)),
    CONSTRAINT ck_notice_delivery_pending     CHECK (status_code <> 'pending' OR next_attempt_at IS NOT NULL),
    CONSTRAINT ck_notice_delivery_attempts    CHECK (attempt_count >= 0),
    CONSTRAINT ck_notice_delivery_next_utc    CHECK (next_attempt_at IS NULL OR DATEPART(TZOFFSET, next_attempt_at) = 0),
    CONSTRAINT ck_notice_delivery_last_utc    CHECK (last_attempt_at IS NULL OR DATEPART(TZOFFSET, last_attempt_at) = 0),
    CONSTRAINT ck_notice_delivery_sent_utc    CHECK (sent_at IS NULL OR DATEPART(TZOFFSET, sent_at) = 0),
    CONSTRAINT ck_notice_delivery_created_utc CHECK (DATEPART(TZOFFSET, created_at) = 0)
);
GO
CREATE UNIQUE INDEX uq_notice_delivery_target ON dbo.notice_delivery (notice_id, channel_code, push_subscription_id);
GO
-- The sender's query: pending deliveries that are due.
CREATE INDEX ix_notice_delivery_due ON dbo.notice_delivery (next_attempt_at)
    WHERE status_code = 'pending';
GO

COMMIT TRANSACTION;
GO
