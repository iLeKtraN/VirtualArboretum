/*
    0014_plant_guess.sql
    What the gardener guesses about a plant before its first buds. Source: docs/adr/0028-looking-back.md, docs/spec/phase-1b.md (P12 to P17).
    Target: SQL Server 2025. Forward-only.
*/

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.guess_kind
(
    code         varchar(32)    NOT NULL,
    name         nvarchar(50)   NOT NULL,
    sort_order   smallint       NOT NULL,
    description  nvarchar(400)  NOT NULL,
    CONSTRAINT pk_guess_kind PRIMARY KEY CLUSTERED (code),
    CONSTRAINT uq_guess_kind_sort_order UNIQUE (sort_order)
);
GO
INSERT dbo.guess_kind (code, name, sort_order, description) VALUES
    ('first_flower',    N'First flower',    10, N'The day the first flower opens.'),
    ('greatest_height', N'Greatest height', 20, N'How tall the plant gets, in centimetres.'),
    ('days_lived',      N'Days lived',      30, N'How many whole days the plant lives.');
GO

-- One guess for each question, never changed. What came of it is worked out, not stored.
CREATE TABLE dbo.plant_guess
(
    plant_id        bigint             NOT NULL,
    kind_code       varchar(32)        NOT NULL,
    guessed_date    date               NULL,      -- first_flower: a day in the gardener's own calendar
    guessed_number  smallint           NULL,      -- greatest_height: centimetres; days_lived: days
    guessed_at      datetimeoffset(3)  NOT NULL,

    CONSTRAINT pk_plant_guess PRIMARY KEY CLUSTERED (plant_id, kind_code),
    CONSTRAINT fk_plant_guess_plant FOREIGN KEY (plant_id) REFERENCES dbo.plant (plant_id),
    CONSTRAINT fk_plant_guess_kind FOREIGN KEY (kind_code) REFERENCES dbo.guess_kind (code),
    CONSTRAINT ck_plant_guess_value CHECK (
        (kind_code = 'first_flower' AND guessed_date IS NOT NULL AND guessed_number IS NULL)
        OR (kind_code <> 'first_flower' AND guessed_date IS NULL AND guessed_number IS NOT NULL AND guessed_number > 0)),
    CONSTRAINT ck_plant_guess_guessed_at_utc CHECK (DATEPART(TZOFFSET, guessed_at) = 0)
);
GO

CREATE TRIGGER dbo.trg_plant_guess_immutable ON dbo.plant_guess
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51050, 'plant_guess rows are immutable (ADR 0028).', 1;
END;
GO

COMMIT TRANSACTION;
GO
