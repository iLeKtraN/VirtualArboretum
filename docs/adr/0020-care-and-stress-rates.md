# 0020. Care and stress rates

Date: 2026-12-22 · Status: **Accepted** 2026-12-24 (Colin) · Amended by ADR 0040 (2026-12-31): a plant no longer gets smaller when its average falls

Answers `KNOWN-GAPS.md` G11. ADR 0008 set how care and neglect work and gave targets. ADR 0017 (8B) put the numbers in a versioned rules file. This ADR sets the formulas and the starting numbers. Everything here is a starting value to tune in play; a retune is a new rules file version, not a new ADR.

## Context

Fixed by accepted ADRs:

| Source | What it fixes |
| --- | --- |
| ADR 0008 | Founder with no care: stress starts ~2.5 days, wilting ~4, death ~7. Water every 2 to 3 days, feed about weekly. A missed weekend wilts but survives. Bands at 0.25, 0.5, 0.8 and 1. Over-care has natural penalties and no cooldowns |
| ADR 0009 | A resurrection plant goes dormant if dryness alone would kill it. Any other death is final, waterlogging and hunger included |
| ADR 0010 | Wilting pauses development. Deadheading delays seeding by at most 30% of the flowering share |
| ADR 0017 | One-hour steps and the order of work inside a step |
| ADR 0019 | Evaporation is a multiplier, 1.0 normal. The fixed environment's soil is 0.3 |

**How the numbers were checked.** A throwaway model of the founder (`annual-01`: `DRT` 0.45, `TRI` 0.76, `VIG` 0.525, `NUT` 0.475) ran ADR 0017's step order hour by hour in the fixed environment. It isn't in the repository. The results below become tests for the real core, which must reproduce them.

## Decision 1: what "stress starts at ~2.5 days" means

ADR 0017 found two readings. Both reach wilting at ~4 days and death at ~7.

| Option | How | For | Against |
| --- | --- | --- | --- |
| **A. Stress first rises at 2.5 days, and slows once wilting (recommended)** | The need line is crossed at 2.5 days. Stress climbs at a third a day, then at half that rate from 0.5 up | Watering every 2 to 3 days keeps the plant healthy, as ADR 0008 promised. The "needs water" notice comes at 2.5 days, with a day and a half before wilting. A wilting plant leaves about three days for rescue | Two speeds instead of one |
| B. The stressed band (0.25) is reached at 2.5 days | The need line is crossed at about day 1, and stress climbs steadily at a sixth a day | One rate | The plant asks for water every day. Watering every 3 days leaves it stressed about a third of the time and at 82% of full size |

## Decision 2: when two needs are unmet at once

| Option | For | Against |
| --- | --- | --- |
| A. The worst one sets the rate (first recommended) | Predictable: neglect never moves faster than the drought timings. One cause to show the gardener | A hungry, dry plant fares no worse than a dry one |
| B. The rates add up | More realistic | A plant that is also hungry dies about a day sooner, for a reason that is hard to see |
| **C. The worst one sets the rate, and any other unmet need adds half of its own (chosen, added 2026-12-24)** | Nearer to life: a hungry, dry plant is worse off than a dry one. The app can still name one main cause and mention the other | In the model, that plant dies about 14 hours sooner than with A |

Colin asked whether A favoured the code or the gardener. It was for the gardener (one clear cause); the code is about the same either way. He chose the middle option, C.

## Decision 3: how much a watering gives

ADR 0008 says watering fills to 1.0, and also that watering a moist plant waterlogs it. The two need one formula.

| Option | How | For | Against |
| --- | --- | --- | --- |
| A. A fixed amount (0.65) | Added to whatever is there | Simple | Watering a very dry plant doesn't fill it. Watering once a day kills the founder in 11 days |
| **B. Fill to 1.0, and only water given above a moist line of 0.75 overflows (recommended)** | New level = 1 + (old level − 0.75), never below 1.0 or above 1.5 | Always fills a dry plant. Once a day is safe for the founder, and a double tap costs almost nothing. Twice a day still waterlogs it | A drought-tolerant plant dries more slowly, so daily watering does harm it. That is intended: the gene changes the care |

## Decision 4: how overfeeding wears off

Nutrients are only used by growth, and a wilting plant doesn't grow. So an overfed plant can wilt, stop growing, never use up the excess, and die from one mistimed feed. In the model, feeding on the day of planting killed the founder on day 10.

| Option | For | Against |
| --- | --- | --- |
| A. Excess leaves only through growth (ADR 0008 as written) | No change | The trap above |
| **B. Anything above 1.0 also washes out at 0.25 a day (recommended)** | The same mistake now costs a few hours of mild stress. Overfeeding again and again still hurts | A small addition to ADR 0008's rule that nutrients drain on growth. It applies only above 1.0 |
| C. Watering flushes the excess | Realistic, and teaches a remedy | The gardener has to know it, and the fix risks waterlogging |

## Formulas and values

Rates are per real day unless marked. A step uses 1/24 of them. Gene names stand for the expressed value.

### Needs

| Rule | Formula or value | Founder |
| --- | --- | --- |
| Drying | 0.36 × evaporation × (1 − 0.35 × `DRT` − 0.15 × `TRI`) | 0.26 a day |
| Dry line | hydration below 0.35 | reached at 2.5 days |
| Nutrient use | 0.0195 × (0.5 + `NUT`) per **biological** day | about 0.09 a real day |
| Hungry line | nutrients below 0.20 | reached at about 9 days |
| Feed | adds 0.6, up to 1.6 | lasts about a week |
| At planting | hydration 1.0, nutrients 1.0 | |

### Stress

| Rule | Value |
| --- | --- |
| Rise while dry | 1/3 |
| Rise while hungry | 0.10 |
| Rise while waterlogged or root-burned | 0.15 |
| Several needs unmet | the largest rise, plus half of each other one |
| Gene effect on rise | × (1.25 − 0.5 × `VIG`) |
| From stress 0.5 up | rise is halved, whatever the cause |
| Fall while all needs are met | 0.35 × (0.5 + `VIG`) × (1 − 0.5 × damaged growth) |
| Leaving a band | stress must drop 0.05 below the line it crossed |
| Glow cost | an expressed `LUM` lowers effective `VIG` by 0.1 × `LUMI`, never below 0 |

### Damage, pruning and the result

| Rule | Value |
| --- | --- |
| Damaged growth | grows 0.5 a day while wilting and 1.0 while dying, only while a need is unmet; clears at 0.1 a day when healthy |
| Lasting size loss | 0.10 a day while dying with a need unmet, 0.05 per healthy cut, at most 0.5 in all |
| Spent flowers | grow 0.04 per biological day of flowering |
| Deadheading | delays seeding by the spent share × the 30% cap, until the cap is used up |
| Trimming | clears damaged growth, so recovery runs at full speed |
| Nothing to prune | below 0.05 of the chosen target, the cut takes healthy growth: stress +0.05 and size loss 0.05 |
| Size reached | `HGT` × (0.5 + 0.5 × quality) × (1 − size loss), where quality runs from 0 at a life average of 0.50 to 1 at 0.95 |
| Flowers | the same quality share. Care lengthens flowering only through deadheading |

Size follows the running average, so a full-grown plant neglected late looks slightly smaller until it recovers.

### Traits

| Trait | Value |
| --- | --- |
| Sticky traps | in poor soil (below 0.4), from `seedling` on, add 0.075 × `TRI` a day while nutrients are under 0.30 (the line in catalogue version 1). On a sport, a quarter of that |
| Resurrection | goes dormant at stress 1 if water is the only unmet need. Watering revives it at stress 0.75, wilting |
| Rebloom | one extra flush at a life average of 0.85 or better, half the length of the first |
| Full-moon bloom | within 0.10 of full in moon phase, about 3 days either side |

## What the model showed

Run with the accepted options, including 2C.

| Care pattern | Result |
| --- | --- |
| None | Dry at 2.5 days, stressed 3.2, wilting 4.0, dying 5.8, dead 7.0. Same for plantings at 00:00, 06:00, 09:00, 12:00 and 18:00 UTC |
| Water every 1, 2 or 2.5 days, feed weekly | Never leaves healthy. Full size, first flower day 17, dies of old age day 26 |
| The same, deadheading every 2 days | Lives 28 days |
| Water every 3 days | Full size, never leaves healthy |
| Water every 3.5 days | Often stressed, 95% size |
| Water every 4 days | Wilts briefly each time, 85% size, lives 29 days |
| Water every 5 days | Dies on day 23 |
| Four days away in mid-life | Just reaches wilting, recovers within a day of watering |
| Rescued on day 6, then kept well | 87% size; 91% if also trimmed, and healthy again 1.7 days sooner |
| Never fed | Stressed day 12, wilting 14, dead 24 |
| Fed every 5 or 10 days | Full size |
| Fed on the day of planting | Mild stress for a few hours, full size |
| Water double-tapped once | No visible effect |
| Watered twice a day | Stressed day 2.5, wilting 4, dead 10 |
| Weakest and toughest genes, no care | Dead at 5.4 and 9.6 days |

With 200 random care schedules, each run once straight through and once split at random days, every pair ended identically.

## Small rules to confirm

| # | Rule |
| --- | --- |
| Q1 | The `needs_water` and `needs_food` events happen when the dry or hungry line is crossed |
| Q2 | Care never kills at the tap. A healthy cut can't lift stress above 0.75 |
| Q3 | Seeds dry out and use nutrients by the same rules as grown plants |
| Q4 | Nutrient use is set per growth form, and only the annual's is set now. Shrubs and trees run many times faster (`PACE`), so the annual's rate would starve a fast tree within hours. Gap W10, for Phase 3 |

## Rules file

`rules/core-rules.v0001.json`. It also carries the stage shares and milestones ADR 0017 accepted. Every rate is per real day unless its name says otherwise.

```json
{
  "version": 1,
  "format_version": 1,
  "needs": {
    "start": { "hydration": 1.0, "nutrients": 1.0 },
    "drying": { "base": 0.36, "drt_effect": 0.35, "tri_effect": 0.15 },
    "dry_below": 0.35,
    "water": { "moist_line": 0.75, "max": 1.5 },
    "hungry_below": 0.20,
    "feed": { "amount": 0.6, "max": 1.6 },
    "nutrient_wash_out": 0.25
  },
  "stress": {
    "rise": { "dry": 0.333333, "hungry": 0.10, "waterlogged": 0.15, "root_burn": 0.15 },
    "other_needs_factor": 0.5,
    "rise_vigour": { "base": 1.25, "vig_effect": -0.5 },
    "slow_from": 0.5,
    "slow_factor": 0.5,
    "fall": 0.35,
    "fall_vigour": { "base": 0.5, "vig_effect": 1.0 },
    "damage_slows_fall": 0.5,
    "bands": { "stressed": 0.25, "wilting": 0.5, "dying": 0.8 },
    "band_margin": 0.05,
    "lum_vigour_cost": 0.1
  },
  "damage": {
    "wilting": 0.5,
    "dying": 1.0,
    "clears_when_healthy": 0.1,
    "size_loss_dying": 0.10,
    "size_loss_max": 0.5
  },
  "prune": {
    "minimum_target": 0.05,
    "healthy_cut": { "stress": 0.05, "size_loss": 0.05, "stress_limit": 0.75 },
    "spent_flowers_per_biological_day": 0.04
  },
  "quality": { "average_low": 0.50, "average_high": 0.95, "share_low": 0.5 },
  "traits": {
    "carn": { "poor_soil_below": 0.4, "gain": 0.075, "sport_share": 0.25 },
    "res": { "revive_stress": 0.75 },
    "rebloom": { "average_at_least": 0.85, "flush_share": 0.5 },
    "full_moon": { "phase_window": 0.10 }
  },
  "growth_forms": {
    "a": {
      "nutrient_use_per_biological_day": { "base": 0.0195, "nut_offset": 0.5 },
      "deadhead_cap": 0.3,
      "stage_shares": {
        "seed": { "of": "MAT", "share": 0.03 },
        "seedling": { "of": "MAT", "share": 0.12 },
        "vegetative": { "of": "MAT", "share": 0.85 },
        "flowering": { "of": "LONG", "share": 0.60 },
        "seeding": { "of": "LONG", "share": 0.25 },
        "senescent": { "of": "LONG", "share": 0.15 }
      },
      "milestones": [
        { "code": "true_leaves", "stage": "seedling", "at": 0.50 },
        { "code": "second_leaf_pair", "stage": "vegetative", "at": 0.15 },
        { "code": "side_shoots", "stage": "vegetative", "at": 0.35 },
        { "code": "half_height", "stage": "vegetative", "at": 0.55 },
        { "code": "full_leaf", "stage": "vegetative", "at": 0.75 },
        { "code": "buds_forming", "stage": "vegetative", "at": 0.90 },
        { "code": "full_bloom", "stage": "flowering", "at": 0.30 }
      ]
    }
  }
}
```

## Limits of the check

The model covered needs, stress, damage, pruning, size and the annual's timing, plus sticky traps on a whole plant. It did not cover resurrection, rebloom, glow, sports, milestones or the moon window. Those values are judgement and need checking when the core is built.

## One-person test

Pass. One file of numbers and about a dozen short formulas. No new dependency, table, migration or service.

## Decision

**Accepted by Colin, 2026-12-24: 1A, 2C, 3B, 4B**, the values above as starting values, and Q1 to Q4. Amends ADR 0008: nutrients above 1.0 also wash out over time.

## Consequences

- `rules/core-rules.v0001.json` is added and G11 closes.
- `SPEC.md` §4 gains the formulas and points to the rules file. §9 gains the care patterns above as tests.
- ADR 0008 gains a note for Decision 4 (excess nutrients wash out).
- Gap W10 (Phase 3) covers nutrient use for shrubs and trees (Q4).
- Spec §3, §4, §5 and §8 are then ready for Colin's approval, which lets the plant core start.
