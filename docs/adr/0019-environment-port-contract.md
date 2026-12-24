# 0019. The environment port contract

Date: 2026-12-22 · Status: **Accepted** 2026-12-22 (Colin)

Answers `KNOWN-GAPS.md` A5 and fills `SPEC.md` §5. Asked for by Colin 2026-12-22. The step function (ADR 0017) and the care rates (G11) both need it. No code is written from it until §5 is approved.

## Context

The port is the only way the plant core sees the world. The core owns the interface; adapters implement it. `ARCHITECTURE.md` holds an unconfirmed first draft, written before the accepted ADRs said what the core needs.

Settled and not reopened:

| Source | What it fixes for the port |
| --- | --- |
| Settled decisions | The world clock gates the biological clock and never sets its rate |
| ADR 0001 | The walk asks the port whether growth was permitted at each step. Splitting a walk never changes its result |
| ADR 0008 | The port supplies the base drying rate and soil nutrients. It is read-only: care never writes to it (2C rejected). Soil moisture belongs to the plant, as its hydration meter |
| ADR 0009 | Night, daytime, moon phase and sun direction come from the port. Frost waits for Phase 2 |
| ADR 0010 | From Phase 2 the port reports flowering season and winter. Phase 1 reports always in season |
| ADR 0017 | Sampled at the start of each one-hour UTC step. The next event is predicted by walking up to 14 days **ahead**. S5: daylight 06:00 to 18:00 UTC, constant evaporation and soil nutrients, always in season, moon phase from the date |

Two consequences shape the contract. The port is asked about the future as well as the past, and it is asked about the same hour more than once, so its answers have to agree.

## Decision 1: what the port reports

| Option | For | Against |
| --- | --- | --- |
| A. The first draft: light level, temperature, soil moisture, season, growth permitted | Already sketched | No Phase 1 rule reads the first four. Soil moisture would duplicate the hydration meter. Evaporation, soil nutrients, moon and sun direction are missing |
| **B. Only what an accepted rule reads (recommended)** | Seven values, each with a named reader. Later phases add a field when a rule needs it, and the compiler then points at every adapter that must supply it | The record grows in Phase 2 (frost, winter) |
| C. Everything later phases might need | Fewer changes later | Guesses at designs not yet made; breaks the "no later-phase features" rule |

### The values, with B

| Value | Type | Meaning | Read by |
| --- | --- | --- | --- |
| `GrowthPermitted` | true/false | The world clock's gate | Biological clock |
| `IsDaylight` | true/false | Day or night. Worked out from the sun direction, so the two can't disagree | Glow, night fragrance, sun tracking |
| `SunAzimuthDegrees` | 0 up to 360, or none at night | Compass direction of the sun (90 east, 180 south) | Sun tracking |
| `MoonPhase` | 0 up to 1 | 0 new, 0.5 full | Full-moon bloom |
| `Evaporation` | 0 to 5 | How fast things dry (Decision 3) | Hydration drain |
| `SoilNutrients` | 0 to 1 | How rich the ground is, 0 barren | Sticky-trap leaves |
| `InFloweringSeason` | true/false | Whether a mature perennial may start a flowering cycle. Always true in Phase 1 | Perennial cycle (ADR 0010); no reader until a shrub or tree exists |

- **Growth and daylight stay separate.** In Phase 1 they are always equal, but from Phase 2 a winter day is light without permitting growth.
- **`InFloweringSeason`** is the one value nothing in Phase 1 reads. It is included because ADRs 0010 and 0017 already name it.
- **How soil nutrients work needs pinning.** ADR 0007 says a sticky-trap plant feeds itself when the soil is *poor*. ADR 0017 says it does so if soil nutrients "allow", which can be read the opposite way. This ADR takes ADR 0007's meaning: traps feed the plant in poor soil. The line that counts as poor goes in the rates ADR (G11). Ordinary plants don't draw on this value; their food is the nutrients meter.

## Decision 2: how the port knows where the plant is

| Option | For | Against |
| --- | --- | --- |
| A. The core passes a location on every call (the first draft) | One environment object serves every plant | The core has to hold a location it never uses, and places leak into plant logic |
| **B. The host hands the core an environment already set up for that plant's place (recommended)** | The core never learns where a plant is. Location, travel and privacy (ADR 0018) stay in the host. Tests just pass an environment | The host builds one environment per place, which is cheap |

## Decision 3: what the evaporation number means

| Option | For | Against |
| --- | --- | --- |
| A. Hydration lost per hour | The core uses it directly | Plant tuning ends up inside every adapter. A care retune would mean editing the world |
| **B. A multiplier, where 1.0 is the fixed environment's normal (recommended)** | The base drying rate sits in the rules file with the other care rates (G11). A hot week in Phase 2 is simply 1.5 | Later adapters must be calibrated against "normal" |
| C. A physical unit (mm of water a day) | Matches weather data | Needs a conversion to hydration that means nothing in Phase 1 |

## Decision 4: how firm an answer is

If the port changes its answer about an hour already lived, a plant visited daily and one visited weekly would live different lives. That breaks ADR 0001's path independence.

| Option | For | Against |
| --- | --- | --- |
| A. Every answer is fixed for ever, past and future | Simplest promise. The Phase 1 environment meets it | Too strict later: when a gardener moves in Phase 2, the coming days have to change |
| **B. The past is fixed; the future is the best current answer and may be revised until it arrives (recommended)** | Keeps path independence. Lets later adapters handle moves and weather. Predictions are only predictions and are redone at every save | Later adapters must date their changes ("from this hour, the new place") instead of overwriting |
| C. No promise | Nothing for adapters to do | Breaks path independence |

A deliberate change to the fixed environment's own values is treated like a rules change (ADR 0017 S2): it applies from each plant's next catch-up.

## Decision 5: where the fixed environment's values live

| Option | For | Against |
| --- | --- | --- |
| **A. A small settings record in the adapter, with the standard values as defaults (recommended)** | Tests and the simulator pass their own values, such as a drought or a permanent night. Nothing to load or version. With evaporation at 1.0 there is little to tune here | Changing a standard value is a code change |
| B. A versioned file, like the rules file | Same pattern as rules and catalogue | A third versioned file for about five values that Phase 2 replaces |
| C. `appsettings.json` | Editable on the host | Easy to change by accident, and nothing records that it changed |

### The standard fixed environment

| Value | Setting |
| --- | --- |
| Daylight | From 06:00 up to 18:00 UTC (S5), so 12 one-hour steps a day. Since ADR 0024 the host can set another time zone |
| Growth permitted | Same as daylight |
| Sun direction | East (90) at 06:00, south (180) at noon, moving 15 degrees an hour |
| Moon phase | From the date: days since the new moon of 2000-01-06 18:14 UTC, over an average cycle of 29.530588853 days |
| Evaporation | 1.0 |
| Soil nutrients | 0.3, meant as poor soil, so sticky traps have a purpose |
| Flowering season | Always |

The moon formula uses the average cycle, so it drifts from the real moon. Against four real full moons in 2024 and 2025 it ran 5 to 10 hours late. That is close enough for a bloom window of a day or more, and needs no dependency.

## Small rules to confirm

| # | Rule | Why |
| --- | --- | --- |
| P1 | The call is synchronous and does no I/O. An adapter that needs stored data loads it before the walk starts | The core has no I/O. A year away is about 8,800 calls |
| P2 | Any UTC instant may be asked for, not only step starts. A non-UTC time is refused | The gardener's view uses the sun and moon as they are now |
| P3 | The adapter must answer at least 14 days ahead | ADR 0017's prediction horizon |
| P4 | The same instant gives the same answer, whatever was asked before or in what order | Path independence |
| P5 | An out-of-range value or a missing answer is an error. The catch-up stops and saves nothing; it never guesses | A guess would become part of the plant's life for good |
| P6 | Adapters round fractional values to 6 places | Matches ADR 0015, so tiny differences between machines can't build up |
| P7 | The port is never told anything about the plant | Keeps it read-only and one-way. Neighbours are a Phase 3 question |
| P8 | One shared set of contract tests runs against every adapter | Phase 2's adapter is checked against the same promises |

## Proposed interface

A sketch, not compiled.

```csharp
/// <summary>The world as one plant sees it. Already bound to that plant's place.</summary>
public interface IEnvironment
{
    /// <summary>Conditions at a UTC instant, past or up to 14 days ahead.</summary>
    EnvironmentSnapshot Sample(DateTimeOffset worldTime);
}

public sealed record EnvironmentSnapshot
{
    public required bool GrowthPermitted { get; init; }
    public required double? SunAzimuthDegrees { get; init; }   // null at night
    public required double MoonPhase { get; init; }            // 0 new, 0.5 full
    public required double Evaporation { get; init; }          // 1.0 = normal
    public required double SoilNutrients { get; init; }        // 0 barren, 1 rich
    public required bool InFloweringSeason { get; init; }

    public bool IsDaylight => SunAzimuthDegrees is not null;
}
```

Range checks (P5) are left out of the sketch.

## Contract tests (P8)

| Test | Checks |
| --- | --- |
| Repeat and shuffle | The same instants asked twice, and in random order, give equal answers (P4) |
| Ranges | Every value is in range and rounded for each hour of a year (P5, P6) |
| Horizon | Now plus 14 days is answered (P3) |
| UTC only | A time with another offset is refused (P2) |
| Fixed environment only | 05:00 is night, 06:00 is day, 17:00 is day, 18:00 is night; exactly 12 growth steps a day; phase is 0 at the reference new moon |

## One-person test

Pass. One interface with one method, one small record and one adapter. No new dependency, service, file format or migration.

## Decision

**Accepted by Colin, 2026-12-22: 1B, 2B, 3B, 4B, 5A**, and P1 to P8 as listed. Clarifies ADR 0017: sticky-trap leaves feed the plant when the soil is poor.

## Consequences

- `SPEC.md` §5 is filled from this ADR and A5 closes.
- `ARCHITECTURE.md` replaces the draft interface. `PlantLocation`, light level, temperature, soil moisture and the `Season` type go.
- The rates ADR (G11) gains three inputs: the base drying rate at evaporation 1.0, the poor-soil line and how near full the moon must be.
- Phase 2 adds frost and winter to the record, and its adapter must date a change of place (4B).
- The database is unaffected.
