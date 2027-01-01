/*
    0031_gardeners.sql
    How gardeners sign in, and invitations for new ones.
    Source: docs/spec/phase-4.md (M12, M13, M21), docs/adr/0047-gardeners-and-visits.md (5A, Y1 to Y7).
    Target: SQL Server 2025. Forward-only.

    No value in an existing row is changed. The first gardener gets an account when the API next starts, with the password it has now.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.account
(
    gardener_id      bigint             NOT NULL,
    public_id        uniqueidentifier   NOT NULL CONSTRAINT df_account_public_id DEFAULT (NEWID()),
    name             nvarchar(30) COLLATE Latin1_General_100_CI_AS NULL,  -- null only for the keeper, until they choose one
    password_hash    varchar(200)       NOT NULL,  -- ASP.NET Core's own salted, slow hash
    sign_in_mark     uniqueidentifier   NOT NULL CONSTRAINT df_account_sign_in_mark DEFAULT (NEWID()),  -- a new one signs every device out
    is_keeper        bit                NOT NULL CONSTRAINT df_account_is_keeper DEFAULT (0),  -- who runs the arboretum and invites
    joined_at        datetimeoffset(3)  NOT NULL,
    access_ended_at  datetimeoffset(3)  NULL,      -- null while they can sign in

    CONSTRAINT pk_account PRIMARY KEY CLUSTERED (gardener_id),
    CONSTRAINT uq_account_public_id UNIQUE (public_id),
    CONSTRAINT fk_account_gardener FOREIGN KEY (gardener_id) REFERENCES dbo.gardener (gardener_id),
    CONSTRAINT ck_account_name CHECK (DATALENGTH(name) >= 4),  -- two characters
    CONSTRAINT ck_account_name_known CHECK (name IS NOT NULL OR is_keeper = 1),
    CONSTRAINT ck_account_keeper_stays CHECK (is_keeper = 0 OR access_ended_at IS NULL),
    CONSTRAINT ck_account_joined_at_utc CHECK (DATEPART(TZOFFSET, joined_at) = 0),
    CONSTRAINT ck_account_access_ended_at_utc CHECK (DATEPART(TZOFFSET, access_ended_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_account_name ON dbo.account (name) WHERE name IS NOT NULL;
GO

CREATE UNIQUE INDEX uq_account_keeper ON dbo.account (is_keeper) WHERE is_keeper = 1;
GO

-- Gone once it is used, withdrawn or replaced, so a row works once.
CREATE TABLE dbo.invitation
(
    invitation_id  bigint             NOT NULL IDENTITY(1, 1),
    public_id      uniqueidentifier   NOT NULL CONSTRAINT df_invitation_public_id DEFAULT (NEWID()),
    secret_hash    binary(32)         NOT NULL,  -- SHA-256 of what is in the link, which is kept nowhere
    gardener_id    bigint             NULL,      -- null to join, or whose lost password it replaces
    created_at     datetimeoffset(3)  NOT NULL,
    expires_at     datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_invitation PRIMARY KEY CLUSTERED (invitation_id),
    CONSTRAINT uq_invitation_public_id UNIQUE (public_id),
    CONSTRAINT uq_invitation_secret_hash UNIQUE (secret_hash),
    CONSTRAINT fk_invitation_account FOREIGN KEY (gardener_id) REFERENCES dbo.account (gardener_id),
    CONSTRAINT ck_invitation_expires_at CHECK (expires_at > created_at),
    CONSTRAINT ck_invitation_created_at_utc CHECK (DATEPART(TZOFFSET, created_at) = 0),
    CONSTRAINT ck_invitation_expires_at_utc CHECK (DATEPART(TZOFFSET, expires_at) = 0)
);
GO

CREATE UNIQUE INDEX uq_invitation_gardener ON dbo.invitation (gardener_id) WHERE gardener_id IS NOT NULL;
GO

COMMIT TRANSACTION;
GO
