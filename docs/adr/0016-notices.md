# 0016. Notices: channels, subscriptions and delivery

Date: 2026-12-10 · Status: **Accepted** 2026-12-10 (Colin)

Answers Colin's request of 2026-12-10: notices must go out by email, by push to a device, and inside the app, and each gardener chooses which **types** of notice they get, at what **level** (urgency), and for which plants (later, which areas or gardeners) they follow. Fills the notice part of `SPEC.md` §8. Closes `KNOWN-GAPS.md` G9 (phasing) and raises G10 (email sending provider). Migration `db/migrations/0008_notices.sql` (below), applied 2026-12-10.

## Context

Settled and not reopened:

- **Where notices come from (ADR 0001, accepted).** Every advance predicts the plant's next notable moment (`plant.next_event_at`, `next_event_kind`). A small in-process job advances plants whose event is due, which writes `plant_event` rows. Notices are written from those. If the job stops, plants stay correct; only notices are late.
- **The notice table was deferred (ADR 0005).** "When notices are specified, a `notice` outbox table is added by a later migration, fed from `plant_event`." `plant_event.kind` and `next_event_kind` stay open codes (ADR 0011).
- **Visiting is read-only (settled).** Following someone else's plant (Phase 4) must only write rows in the follower's own data, never change the followed plant.
- **Conventions.** Lookups are seeded tables with foreign keys (ADR 0011), `sort_order` in steps of 10, `snake_case`, UTC `datetimeoffset` with check constraints (ADR 0005). No cloud-only dependencies. The plant core never knows about notices: they are written by the host.

Event kinds the core already produces (ADRs 0004, 0008, 0009, 0010): `stage_changed`, `stressed`, `wilted`, `dying`, `recovered`, `died`, `dormant`, `revived`, `trait_discovered`, `sport_arose`; predicted `next_event_kind` values include needs water, needs food, condition change and `stage_change`.

What this ADR does **not** cover: authentication and how a gardener proves an email address is theirs (that is the auth design; here only `verified_at` is stored), quiet hours, daily email digests, a native phone app, and notices about other gardeners or regions (Phase 4 adds rows, not tables; see Decision 4).

## Decision 1: when notices are built (phasing)

Phase 1 is one plant, one gardener (`SPEC.md` §1). Notices are what bring a gardener back to a 4-week annual before it wilts, so they are worth having early, but email and push each add moving parts.

| Option | What ships in Phase 1 | For | Against |
| --- | --- | --- | --- |
| A. Everything in Phase 1 | Schema, in-app, web push and email | Colin's full ask, soonest | Email needs a sending provider, a sending domain (SPF, DKIM) and address verification, which needs auth; Phase 1 has no auth (`KNOWN-GAPS.md`, deliberate omissions) |
| **B. Schema for all three now; in-app and web push in Phase 1; email when G10 is settled (recommended)** | Tables and lookups for all channels; Phase 1 host writes notices and sends web push; email adapter added once a provider is chosen | The wilting alert works on a phone in Phase 1. No schema change when email arrives: it is a lookup row that already exists plus an adapter. The hard email questions get their own decision | Email arrives a little later than the rest |
| C. Schema only; build notices after Phase 1 | Nothing sent in Phase 1 | Smallest Phase 1 | A Phase 1 plant can die unseen, which undercuts the engagement goal Colin named in ADR 0001 |

Areas and other gardeners' plants (Colin's "which plants or areas they follow") need regions and other gardeners, which arrive in Phases 3 and 4. The schema is shaped for them now (Decision 4), but no area scope is seeded until then.

## Decision 2: channels

| Option | How | For | Against |
| --- | --- | --- | --- |
| In-app inbox | `notice` rows shown in the app; the app polls (or later streams) unread count | No third party at all. Also the history: every notice the gardener received | Only seen when the app is open |
| **Web push (recommended for "on device")** | Standard Web Push with VAPID keys; the browser or installed web app registers a push subscription; the server sends encrypted payloads | Open standard, no account with Google or Apple, works on desktop and Android, and on iPhone/iPad (iOS/iPadOS 16.4+) when the web app is added to the home screen. One .NET library (for example `Lib.Net.Http.WebPush`) | Messages pass through each browser vendor's push service (standard protocol, nothing to sign up for or pay). iPhone users must add the app to the home screen first. Needs a service worker in the front end |
| Native app push (APNs, FCM) | A native mobile app registers with Apple and Google | Best phone experience | Needs a native app, an Apple developer account and Firebase project: fails the one-person test for now. Can be added later as one more channel row |
| **Email (recommended, built when G10 is settled)** | SMTP to a relay chosen by Colin; one .NET library (MailKit) | Reaches people who never installed anything. SMTP is a standard, so the relay is swappable and not a cloud-only lock-in | Needs a relay, a sending domain with SPF/DKIM, verified addresses and an unsubscribe link. Easy to over-send; defaults keep email for urgent notices only |

**Recommended channels:** `in_app`, `web_push`, `email`. Native push is not seeded; adding it later is one lookup row and an adapter.

## Decision 3: what "type" and "level" mean

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Type only | Gardener ticks the kinds they want | Simplest | No way to say "only tell me when it matters" without understanding every kind |
| B. Level computed per event | Each notice gets a level from the event's detail (e.g. condition change to dying = urgent) | Fewer kinds | The level rule lives in code and can't be listed or changed as data |
| **C. Fine-grained kinds, each with a fixed level, grouped into categories (recommended)** | `notice_kind` rows carry a `category_code` and a `level_code`. "Wilting" and "dying" are separate kinds with different levels | Level and type are both plain data that can be listed, joined and shown in a settings screen. A gardener can choose by category ("discoveries"), by single kind, or by level ("urgent only") | More kinds; new kinds come by migration, which is the existing rule for lookups |

Proposed levels (`notice_level`; `sort_order` doubles as the rank, so a level inserted between keeps comparisons right):

| Code | Name | Sort | Meaning |
| --- | --- | --- | --- |
| `info` | Info | 10 | Good to know; nothing to do |
| `notable` | Notable | 20 | Worth a look when convenient |
| `important` | Important | 30 | Needs attention soon |
| `urgent` | Urgent | 40 | Act now or the plant suffers lasting harm |

Proposed categories (`notice_category`): `care` 10, `growth` 20, `discovery` 30. Phase 4 adds `social`.

Proposed kinds (`notice_kind`):

| Code | Category | Level | Sort | From |
| --- | --- | --- | --- | --- |
| `needs_water` | care | important | 10 | Predicted event: hydration reaches the need line |
| `needs_food` | care | notable | 20 | Predicted event: nutrients reach the need line |
| `stressed` | care | notable | 30 | `plant_event` `stressed` |
| `wilting` | care | important | 40 | `plant_event` `wilted` |
| `dying` | care | urgent | 50 | `plant_event` `dying` |
| `recovered` | care | info | 60 | `plant_event` `recovered` |
| `died` | care | important | 70 | `plant_event` `died` |
| `stage_changed` | growth | notable | 80 | `plant_event` `stage_changed` (sprouted, flowering, seeding...) |
| `dormant` | growth | notable | 90 | `plant_event` `dormant` |
| `revived` | growth | info | 100 | `plant_event` `revived` |
| `trait_discovered` | discovery | important | 110 | `plant_event` `trait_discovered` (the rare surprises) |
| `sport_arose` | discovery | important | 120 | `plant_event` `sport_arose` |

The mapping from `plant_event.kind` to `notice_kind` lives in the host, not the core, so new hidden traits still need no migration: they all arrive as `trait_discovered`.

## Decision 4: how a gardener's choices are stored

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Per-channel switches | On/off and a minimum level per channel | Tiny | Can't mute one plant or one category |
| **B. Rule rows, most specific wins (recommended)** | `notice_subscription` rows: gardener, channel, scope (all my plants, one plant; later a gardener or region), optional category or kind, minimum level, enabled. A gardener stores only what differs from the defaults | Covers every example Colin gave ("urgent only by email", "everything about this plant", "no growth notices by push") with one table. New scopes are lookup rows plus one nullable foreign key column | The matching rule must be written down and tested (below) |
| C. Full matrix | One row per gardener × kind × channel, created at sign-up | Explicit | Every new kind needs a backfill for every gardener; no way to say "this plant" |
| D. JSON preferences document on `gardener` | One document | No migration when it changes | Can't be enforced by foreign keys or queried to find followers; breaks the lookup convention |

**Defaults without rows.** `notice_channel.default_min_level_code` gives each channel a default, used when no rule matches: `in_app` from `info`, `web_push` from `important`, `email` from `urgent`. A new gardener gets sensible notices with zero rows.

**Matching rule (Option B).** For a notice (recipient, kind, its category, its level, plant) and one channel:

1. Collect the recipient's rules for that channel whose scope matches the plant (`plant` scope with that `plant_id`, or `own_plants` when the recipient owns it) and whose target matches (that `kind_code`, or that `category_code`, or neither, meaning all).
2. Pick the most specific: scope first (`plant` beats `own_plants`), then target (kind beats category beats all). The unique index guarantees one rule per combination, so there is never a tie.
3. No rule: use the channel default. Rule disabled: don't send. Otherwise send when the notice's level rank is at least the rule's minimum.

Examples: "mute this plant on push" is one row (`web_push`, `plant`, plant 7, all, disabled). "Tell me about every discovery by email" is one row (`email`, `own_plants`, category `discovery`, min `info`).

**Following others (Phase 4, not seeded now).** A `gardener` or `region` scope adds a row to `notice_scope` and one nullable foreign key column on `notice_subscription`. The follower's subscription is their own row, so following stays a read-only relationship with the followed plant.

## Decision 5: notice and delivery records

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. Send straight from the job | Job sends email and push as it advances plants | Fewest tables | A slow or failing email relay stalls plant advancing; no retry, no history, no in-app inbox |
| **B. `notice` per recipient plus `notice_delivery` per external send (recommended)** | The job writes one `notice` per recipient (the in-app inbox row, with read state) and one `notice_delivery` per email or per push device, all in the same transaction as the plant's catch-up. A separate in-process sender works through pending deliveries with retries | Transactional outbox: a notice is never lost or sent twice for one event. Plant advancing never waits on the network. History of what was sent and why it failed | Two tables, one more loop in the same in-process job host |
| C. External queue (RabbitMQ, a cloud queue) | Notices go to a broker | Scales | Another service to run; cloud queues are ruled out |
| **D. B plus an in-process `System.Threading.Channels` queue (recommended, raised by Colin 2026-12-10)** | Same tables as B. After the transaction commits, the writer puts the new delivery ids on a bounded `Channel<long>`; the sender reads from it with retry and backoff. On startup, and every minute as a safety net, the sender also reads due `pending` rows from the table, so nothing is lost if the app restarts with items still in the channel. The dead-letter list is the rows with status `failed` | Sends right away instead of waiting for a poll. Channels are part of .NET, no new dependency. The table keeps the durability, retry history and dead letters that an in-memory queue alone can't | Two paths into the sender (channel and table), so the sender must ignore a delivery that is no longer `pending` |
| E. Channels only, in memory | Notices go straight onto a `Channel<T>` with retry and a dead-letter channel; no delivery table | Least code | Anything queued is lost when the app restarts or IIS recycles it; no record of what was sent or why it failed |

Details with 5B:

- **Idempotency.** `notice.dedupe_key` is unique per recipient, for example `plant_event:123` or `needs_water:<plant>:<due time>`, so a retried job writes nothing twice.
- **In-app is a flag, not a delivery.** `notice.in_app` says whether it shows in the inbox. A notice row exists when at least one channel accepted it; otherwise nothing is written.
- **Text is rendered when the notice is written** (`title`, `body`), so the inbox, email and push all say the same thing and old notices don't change when templates do. Links use `plant_id`.
- **One delivery per push device.** A gardener can have several browsers or phones; each `push_subscription` gets its own delivery row. A push service answering 404 or 410 means the device unsubscribed: the sender sets `revoked_at`.
- **Retries.** Status `pending`, `sent`, `failed`, `cancelled` (lookup `delivery_status`). Backoff by `next_attempt_at`; after 5 attempts, `failed`. A care action that makes a pending notice moot (watered before the "needs water" email went) cancels its pending deliveries.
- **Email needs a verified address.** No delivery row is created for an unverified address.
- **Read state** (`read_at`, `dismissed_at`) is the only thing that changes on a notice, so `notice` is not append-only. Retention (deleting old notices) is left for later; nothing grows fast with one gardener.

## One-person test

Pass for Option B in Decisions 1 and 5: eleven small tables (six of them lookups), no new service, the sender runs in the same process as ADR 0001's job. Web push needs no account anywhere. Email is the part that tests the one-person rule (relay, DNS records, bounces), which is why Decision 1 gives it its own gap (G10). Native app push fails the test today and is left out.

New dependencies when the code is written, to be noted in `ARCHITECTURE.md` then: a Web Push library (for example `Lib.Net.Http.WebPush`) and, with G10, MailKit. VAPID keys live in configuration (user secrets), never in the database.

## Recommendation

**1B, 2 (in-app, web push, email), 3C, 4B, 5D.**

## Decision

**Accepted by Colin, 2026-12-10:**

- **1B.** All tables now; in-app and device (web) push built in Phase 1; email added later, once G10 is settled.
- **2:** in-app and web push now, email later. Native app push left out.
- **3C.** Fine-grained kinds with a category and a fixed level.
- **4B,** rule rows with most specific wins. Colin keeps **4C** (full matrix per gardener, kind and channel) as the fallback if B proves lacking; moving to C would be a new ADR and migration.
- **5D.** Colin asked whether C# Channels with retry and a dead-letter queue would do; that is Option D (B's tables plus a Channel), not Option C (an external broker). He chose D: the tables are the durable record, a bounded `Channel<long>` wakes the sender, and `failed` rows are the dead-letter list.

## Consequences

- `SPEC.md` §8 points here for notices; §1 gains notices in Phase 1 scope if 1B is accepted.
- `KNOWN-GAPS.md`: G9 (which channels ship in Phase 1) closes with Decision 1; G10 (email relay and sending domain) stays open until chosen.
- The host gains a mapping from `plant_event` kinds and predicted events to `notice_kind`, and a startup check that the codes it uses exist in the lookups (as ADR 0011 does for stages).
- The front end gains a service worker for web push and a settings screen that reads the lookups.
- Phase 4 adds scope rows and columns, not new tables.

## While building (2026-12-24)

In-app notices and web push are built. The settings offer `web_push` only when the host has its keys.

- The words are made in `NoticeText` (`VirtualArboretum.Persistence.SqlServer`), beside the transaction that saves them. A `milestone` gives no notice (ADR 0017).
- Every notice so far comes from a logged event, thirst and hunger included, so the dedupe key is always `plant_event:<id>`.
- An event found late, such as after the host was down, still gives a notice dated when it happened. A device is sent only what still holds: "needs water" isn't sent if the plant has been watered or has died, but a death or a discovery always is.
- The API reads and replaces the gardener's rules for all their plants. Rules for one plant are honoured but can't be set yet: there is one living plant at a time.
- Web push uses `Lib.Net.Http.WebPush` 3.3.1. The other candidate, `WebPush`, brings in `Portable.BouncyCastle`; this one uses .NET's own cryptography.
- Taking a delivery counts the try and puts off the next one (1, 5, 30, then 120 minutes) before anything is sent. If the program stops halfway, the message is sent again, so in rare cases twice.
- Any recorded care calls off that plant's waiting `care` notices. So does reading or dismissing the notice, or a day going by.
- 404 and 410 remove the device; 400 and 413 give up at once; anything else is tried up to five times.
- The channel wakes the sender. The database is what decides whether something is sent.
- Signing out doesn't stop notices to a device. The page should offer to remove it.

## Migration `0008_notices.sql`

```sql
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
```

Checks to run on a scratch database before applying: all seeded codes present with steps of 10; a `plant` rule without `plant_id`, a rule with both category and kind, and a duplicate rule are rejected; a web push delivery without a device and an `in_app` delivery are rejected; a second notice with the same recipient and `dedupe_key` is rejected; the runner's dry run shows only 0008 pending.

Run 2026-12-10 on scratch database `VirtualArboretum_scratch_0008` (0001 to 0008, catalogue, founder): every check above passed (547 for checks and foreign keys, 2601/2627 for unique indexes, including duplicates with NULL columns); 21 foreign keys and 21 check constraints trusted. Scratch dropped. Backup `VirtualArboretum-pre-0008-20261210T075627Z.bak` (verified). Applied to `VirtualArboretum` at 08:12 UTC; second dry run clean.
