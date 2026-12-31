# Specification: Phase 2, Real Time and Place

Version 1.0.5 · Status: **Approved** 2026-12-25 · Owner: Colin

Choices behind it: `../adr/0029-seasons-rain-and-place.md`, `../adr/0030-place-and-weather-in-the-database.md` and `../adr/0031-real-weather.md` for how parts 1 and 2 are built, and `../adr/0018-seed-seasons-and-wild-hotspots.md` for the seed shelf. It adds to the approved Phase 1 spec (`../SPEC.md`). Still one gardener and one living plant at a time.

It is built in three parts, each useful alone: **(1)** place, seasons, the two spots and frost, with made-up weather; **(2)** real weather; **(3)** the seed shelf.

## 1. Place

| # | Rule |
| --- | --- |
| R1 | The gardener sets a place once, by letting the device find it or by tapping a simple world map. It is needed only for growing outdoors |
| R2 | The device works out the hexagon it is in (H3 size 4, about 45 km across) and sends only its number. No coordinates are sent or stored |
| R3 | The place is never shown to anyone else, and never sent with anything that names the gardener or a plant |
| R4 | It can be changed at any time. A plant outdoors moves with it from that hour, and its past stays as it was |

## 2. The two spots

| | Outdoors | Greenhouse |
| --- | --- | --- |
| Light | The real sun at the middle of the hexagon | 12 hours a day, all year, from lamps |
| Water | Rain, and the gardener | Only the gardener |
| Drying | By the weather | Always the same |
| Frost | Yes | Never |

| # | Rule |
| --- | --- |
| R5 | The gardener chooses the spot when planting. Later the plant can be moved at any time, as often as they like. A move counts from the hour it is made and stands in the journal |
| R6 | The greenhouse gives exactly the conditions of Phase 1. Every plant from before Phase 2 is in it and lives on unchanged, its replay included |
| R7 | A dead plant stays where it died |

## 3. Seasons

| # | Rule |
| --- | --- |
| R8 | Outdoors a plant grows in daylight while it is at least 5 °C. Warmth beyond that doesn't make it grow faster: the world opens and shuts the gate and never sets the speed |
| R9 | A hexagon's **growing season** is the time of year when its usual daily average is at least 10 °C. It can be the whole year, or never |
| R10 | A seed planted outdoors out of season rests until the season starts. It doesn't dry out, starve or freeze. The page says so before planting, with the date, and offers the greenhouse. A resting seed can be moved |

What that gives, from a trial with rough monthly figures typed in for five cities and made-up weather, 40 lives for each start, water when thirsty:

| Planted outdoors | January | April | July | October |
| --- | --- | --- | --- | --- |
| Los Angeles | 31 days | 25 | 22 | 29 |
| Seattle | rests | 26 | 22 | 30 |
| Oslo | rests | rests until May, then 20 | 17 | rests |
| Phoenix | 30 | 25 | 22 | 29 |
| Singapore | 25 | 25 | 25 | 25 |

A life in the greenhouse takes 27 days.

## 4. Water and frost outdoors

| # | Rule |
| --- | --- |
| R11 | **Drying** is half fixed and half by the weather. In a normal week it is as in the greenhouse. In great heat it is up to about twice as fast, and in cold wet weather about half |
| R12 | **Rain** fills the plant's water, about a full drink for 10 mm. It never fills beyond full, so rain can't drown a plant. It brings no food |
| R13 | **Frost** harms from the first hour below 0 °C, like other stress. From healthy, one night of 10 hours leaves a plant stressed but not wilting. After about 36 hours of frost without a break it dies. Hours above 0 °C let it recover |
| R14 | A plant killed by frost has "frost" as its cause of death. The words for its condition say "too cold" while frost is harming it |

From the same trial, with half the drying fixed: a gardener waters about every 5 days in a Seattle autumn, every 4 to 5 in Singapore, every 2 in a Los Angeles summer and every 1.7 in a Phoenix summer. In the greenhouse it is every 2.5 days. If drying followed the weather in full, Phoenix would need water every day and Seattle in winter almost never. **A plant left alone outdoors still mostly dies:** none lived through a Los Angeles summer, and about 3 in 10 did in Singapore. A garden that needs nobody is for Phase 3 (KNOWN-GAPS W12).

A plant put out in an Oslo January died after about 2 to 3 days, and never in the first night. Those rates are starting values in the rules file.

## 5. Frost warning

| # | Rule |
| --- | --- |
| R15 | When frost is expected within the next 48 hours, the plant's page says when, and offers to move the plant into the greenhouse |
| R16 | A notice says the same, once for each cold spell. It is a care notice, level important, so it follows the gardener's choices. It isn't sent for a plant in the greenhouse or a resting seed |

## 6. Weather

| # | Rule |
| --- | --- |
| R17 | Weather is kept by the hour for each hexagon that has a plant outdoors: temperature, rain, and how fast things dry. Everyone in the hexagon has the same. The page also shows the weather at the gardener's place while nothing stands outdoors there; that isn't kept. The page also gets clouds, wind, humidity and visibility, only for the eye: they are never kept or made up (ADR 0042) |
| R18 | **Part 1, made up.** Worked out from the hexagon's climate, the date and a fixed seed: the same every time it is asked. It has warm and cold spells and wet and dry ones, not a steady average |
| R19 | **Part 2, real.** From Open-Meteo, for the middle of the hexagon, about four times a day in one request: the past days and the coming 16 |
| R20 | Coming hours may change with each forecast. **An hour that has passed never changes again**, whether it was real or made up |
| R21 | Hours that are missing are first asked for again, up to 92 days back. If the service doesn't answer, they are made up, and the plant lives on without waiting for more than a minute |
| R22 | The page shows the weather outdoors in one line, such as "8 °C, light rain", and says whether it is real or made up. It credits Open-Meteo. °F is used where the device's region uses it |
| R23 | Needs are worked out with the rain to come: "Needs water on Thursday", not tomorrow, if rain is on its way |
| R24 | The drawing shows rain while it rains and frost on the ground while it freezes. With reduced motion the rain stands still |

**Climate** is what is usual in a hexagon: for each month the day and night temperature, the rain, and how many days it rains. It is worked out from ten years of daily values, asked once from NASA's POWER service when a hexagon is first used, and then kept. If that service doesn't answer, the page says to try again later, and the greenhouse can be used meanwhile.

## 7. The seed shelf

| # | Rule |
| --- | --- |
| R25 | Three common annuals are always there: today's founder and two new ones |
| R26 | Four seasonal annuals, one for each season, are there for their 13 weeks every year. The shelf shows what comes next and when. No seed is ever gone for good |
| R27 | The seasons begin on March 1, June 1, September 1 and December 1, the other way round south of the equator. Where the warmest and coldest months differ by less than 5 °C, the year starts with the rains instead: the spring seed comes with the first wet month |
| R28 | A gardener can take one of each seasonal seed in its season. It is kept in a drawer, never spoils, and can be planted whenever no plant is alive |
| R29 | New seasonal seed is told in the list of notices only, never on a device. No countdown and no hurry |
| R30 | The packet shows what it shows today (SPEC §6.5). Hidden traits stay hidden |

The six new plants are designed in an ADR of their own at the start of part 3, from the genes that exist.

## 8. What doesn't change

- Genes, the plant's clock, care, stress and the state format stay as they are. The second version of the rules file only adds the lines for rain, frost and drying. **A test proves that a life in the greenhouse comes out the same, hour by hour, under both versions**, so old replays stay exact. G21 stays open for the first version that does change one.
- The plant core still knows nothing about places, weather services or the shelf. The port gains three values: rain, frost and whether seeds may sprout.
- Nothing stops when an outside service does.

**Left out:** shrubs, trees and saplings, winter rest, plants that affect each other, and planting from a shared code (Phase 3); other gardeners' places and checking a place (Phase 4); storms, snow and wind that harm or carry pollen (Phase 5).

## 9. Acceptance criteria

| # | Criterion | Proof |
| --- | --- | --- |
| D1 | The first real plant and its replay are unchanged by the update | Test on both versions of the rules, and tried on a copy of the real database |
| D2 | No coordinates leave the device or stand in the database or the logs | Test, and the requests looked at by hand |
| D3 | A plant outdoors lives the same life whether it is looked at every hour or once a month, also when a service was down in between | Random-schedule test |
| D4 | With every outside service switched off, planting, care, both spots and notices work | Tried in the containers |
| D5 | Sunrise and sunset are within 5 minutes of a published table, for five places from the equator to 65 degrees | Test |
| D6 | A plant in Colin's hexagon sees the rain that fell there, compared over a week | Tried by hand |
| D7 | A frost warning reaches a phone at least a day before the frost, when the forecast had it | Test with a made-up forecast; tried once on a phone |
| D8 | Each seasonal seed comes back a year later, north, south and in the tropics | Test |
| D9 | The new parts work by keyboard, at phone size and with a screen reader's rules | As in Phase 1 |

## 10. Build order

1. **Seasons.** Try NASA POWER for a few hexagons first, since the climate depends on it. Then the rules file, version 2, and its test; the outdoors adapter, which passes the same contract tests as the fixed one; migration 0015 (hexagons and their climate, where each plant was and since when, the hours of weather that have passed); the place, the two spots and the frost warning on the page.
2. **Real weather.** Try Open-Meteo first. Then the fetching job and its gaps, and the weather line.
3. **The seed shelf.** The ADR for the new plants, then migration 0016 (seeds in the drawer), a reviewed file for what is on the shelf when, and the shelf on the page.

Each migration needs Colin's go-ahead for the real database.

## Spec changelog

| Version | Date | Change |
| --- | --- | --- |
| 0.1 | 2026-12-25 | First draft |
| 1.0.5 | 2026-12-31 | R17: clouds, wind, humidity and visibility for the page (ADR 0042) |
| 1.0.4 | 2026-12-31 | R17: the weather at the gardener's place is shown without a plant outdoors too, as agreed in the review of the front end's proposal |
| 1.0 | 2026-12-25 | Approved by Colin, with six new plants |
| 1.0.3 | 2026-12-25 | Part 3 built. The plants are in ADR 0032, the small rules in ADR 0033 (K1 to K9) |
| 1.0.2 | 2026-12-25 | Part 2 built. Its small rules are in ADR 0031 (W1 to W7) |
| 1.0.1 | 2026-12-25 | Part 1 built. The small rules the spec left open are in ADR 0030 (S1 to S8) |
