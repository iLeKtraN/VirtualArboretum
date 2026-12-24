# 0024. Drawing the plant

Date: 2026-12-24 · Status: **Accepted** 2026-12-24 (Colin): 1A, 2A, 3A, 4A, 5A, 6B, 7B, D1 to D8

Answers `KNOWN-GAPS.md` G5 (how the plant is drawn) and G17 (what the page says about a seed), and fills `SPEC.md` §6. The page (milestone 1.10) waits for it. No drawing code is written until this is decided and §6 is approved.

## Context

What the picture has to show follows from decisions already accepted:

- **The body:** six stages (ADR 0010), height, leaf form, glands and hairs, flower colour and form (ADR 0007), and the small steps inside a stage, such as side shoots and buds (ADR 0017).
- **How it is doing:** drooping, wilting, browning, death in any stage, spent flowers and damage to prune, dormancy (ADRs 0008, 0009). A well-kept plant grows bigger and flowers more.
- **A mutated branch** with its own look, which can be cut (ADR 0021).
- **Hidden traits** as overlays or small movements (ADR 0009).
- **Taps:** touching the plant closes the leaves of one that can (SPEC §7.3).

Settled and not reopened: the genome, random seed and stress numbers are never sent to the page (ADR 0023, SPEC §7), and one person must be able to build and maintain it.

The sketches below were made by a throwaway script of about 100 lines, which is not in the repository. They show that code alone can draw all this, and give the styles something to be judged by. The final drawing would be more refined.

## Decision 1: where the picture comes from

| Option | For | Against |
| --- | --- | --- |
| **A. Drawn by code from the plant's looks (recommended)** | Every plant differs. Growth, droop and browning are numbers, so they change smoothly. A new trait is one more function. Hybrids (Phase 3) need no new art. Nothing to buy or draw by hand | Drawing by numbers takes patience to look good |
| B. Ready-made pictures, chosen by genome and stage | Each picture can be beautiful | Six stages, five conditions, three colours, two petal forms, two leaf forms and a mutated branch multiply into hundreds of pictures, and every trait doubles them. Growth jumps |
| C. Ready-made parts (leaf, petal, pod) placed by code | Art where it shows, variety from code | The parts must be drawn and kept in one style. Bending and browning them is harder than drawing them |
| D. Pictures from an image-generating service | Rich pictures with little work | The same plant looks different each time. A paid outside service, which goes against self-hosting |

A can grow into C later, one part at a time, if a part drawn by code disappoints.

## Decision 2: what it is drawn with

| Option | For | Against |
| --- | --- | --- |
| **A. SVG (recommended)** | Built into every browser. Sharp at any size. Each leaf can be tapped and moved with CSS, and the picture can carry a text description. Can be checked in tests as text | Slows down with many thousands of shapes. The sketch in flower has about 900, so one plant is far below that. A garden view (Phase 3) may need simpler plants |
| B. Canvas | Fast with many plants | Taps, movement and descriptions have to be built by hand. Blurry unless redrawn for each screen |
| C. 3D (WebGL) | A plant you can turn around | A large library and far more work for each trait. Fails the one-person test |

## Decision 3: the style

![The same plant in three styles](images/0024-styles.png)

| Option | For | Against |
| --- | --- | --- |
| **A. Botanical illustration (recommended)** | Fits an arboretum. Fine lines can show hairs, glands and thorns, which matter here because they are genes | The most lines to get right |
| B. Flat and modern | Clean and quick. Sharp when small | Small traits such as hairs are hard to show |
| C. Pixel art | Charming, and suits a virtual pet | Too coarse for hairs and glands. Growth and droop look jumpy. A code-made version needs hand touch-up |

**Chosen by Colin, 2026-12-24: A.** This is mostly taste. All three are possible with Decisions 1A and 2A, and the code differs mainly in the last step.

![Stages, conditions and mutated branches in style A](images/0024-states.png)

## Decision 4: what the server tells the page

| Option | For | Against |
| --- | --- | --- |
| **A. Only what can be seen: height, leaves, flowers, droop and so on (recommended)** | Nothing hidden leaks. The rules for what shows live in one tested place, in C#. The page only draws | The list has to grow with each new visible trait |
| B. The genome and state, and the page works out the looks | No new list | Leaks every hidden trait to anyone who opens the browser's tools. The gene rules would exist twice |
| C. A finished picture drawn on the server | The page is simplest, and the picture could be used in e-mail | Drawing in C# is slower to tune than in the browser. Movement and taps are harder |

## Decision 5: which hidden traits are drawn now

ADR 0009 planned thirteen Phase 1 effects and named a fallback if drawing proved too much. Since ADR 0021, it is known exactly what a plant grown from the one founder can show in Phase 1: sticky traps, glow, three kinds of mimicry, touch-closing leaves, night scent, condition-coloured leaves and stress thorns, always on its mutated branch.

| Option | For | Against |
| --- | --- | --- |
| **A. Those that can appear in Phase 1 (recommended)** | Everything that can happen can be seen | The others wait for the phase or founder that makes them possible |
| B. All Phase 1 effects of ADR 0009 | Complete | Iridescent petals, crystal sap, full-moon bloom, resurrection, sun-tracking, pods that rattle or pop, weeping and corkscrew forms and rebloom would be drawn and tested, though nobody could ever see them in Phase 1 |
| C. None yet, just the ordinary looks | Soonest | A trait could be announced and not be visible |

The plant core already handles all of them. This is only about drawing.

## Decision 6: what a seed says about itself (G17)

| Option | For | Against |
| --- | --- | --- |
| A. Its name only | Nothing to do | "First annual" says little |
| **B. A seed packet: the plant in full flower, drawn by the same code, with its visible looks, height and how long it lives (recommended)** | Tells the gardener what they are choosing, like a real packet. Worked out from the genes that show, so it can't give away hidden ones and needs no writing | No personality beyond the facts |
| C. A description written for each founder | The most charm | Text to write and keep correct for each founder, and a migration to store it |

## Small rules

| # | Rule |
| --- | --- |
| D1 | The small differences between plants (which way a stem leans, how leaves are spaced) come from the plant's public id. They stay the same for its whole life and give nothing away. Its secret seed is not used |
| D2 | The picture grows smoothly, not only when a stage changes |
| D3 | A mutated branch is a side shoot in the upper half. If it is cut, a stub stays |
| D4 | The plant moves (added after Colin asked about animation): a slight sway, leaves that lift after watering, spent flowers that fall when pruned, leaves that close when touched, and a glow that can pulse. Whole leaves and branches move, not single lines, to stay smooth on a phone. With the device's "reduce motion" setting on, things change without moving. Playing back the growth since the last visit is left for later |
| D5 | The picture has a description in words, made from the same looks. It never replaces the words and meters of SPEC §7.2 |
| D6 | Scent can't be drawn, so it shows as faint drifting curls at night |
| D7 | A plant that has died stays drawn as it died, brown |
| D8 | The background is light by day and dark by night, following the plant's own world. See Decision 7 |

## Decision 7: when the plant's day is (G18)

The fixed environment's day runs from 06:00 to 18:00 UTC (ADR 0019). In Los Angeles that is about 22:00 to 10:00, so the plant's night would fall in the gardener's day. Until now nobody could see it. With D8, and glow and scent that show at night, it becomes visible.

| Option | For | Against |
| --- | --- | --- |
| A. Leave it on UTC | Nothing to do | The plant sleeps through the gardener's day, and glow shows at noon |
| **B. A time zone setting on the host, so the fixed day is 06:00 to 18:00 there (recommended)** | Day and night match the window. One setting, one small change to the fixed environment. Still 12 hours of growth on every date, also when the clocks change | Changing it later alters the day a living plant is in, so set it before the first real seed is planted |
| C. Take the time zone from the gardener's device | Nothing to set | The device can travel, and a past day must never change (SPEC §5). Real location is Phase 2 |

## One-person test

Pass with the recommended options: no art to make, no service, no drawing library, and one function per visible thing. 2C and 1D fail. 1B fails by the number of pictures.

## Recommendation

**1A, 2A, 3A, 4A, 5A, 6B, 7B, and D1 to D8.**

## Consequences

If accepted:

- `SPEC.md` §6, drafted from these recommendations, is approved. G5, G17 and G18 close.
- The core or host gains the looks: a tested step from genome, state and time to what can be seen.
- `GET /api/plant` gains the looks, and `GET /api/seeds` gains the packet.
- Milestone 1.10 can start, with the front-end tools still to be confirmed (`ARCHITECTURE.md`).
- The fixed environment gains a time zone, UTC unless set, and the host a setting for it.
- No migration.

## Settled while building the looks (2026-12-24)

- The looks are worked out in the core (`PlantLife.Look`, `Portrait`), beside the rules they depend on. Their numbers live in code, not in the rules file, because they change nothing about how a plant lives.
- Counts have a fraction, so that growth is smooth: 3.4 pairs of leaves are three full ones and a fourth that is 40% grown.
- Watering lifts drooping leaves part of the way at once. The rest follows as stress falls over the next days.
- A hidden trait is in the looks only after it was found, and glow, scent and changed leaf colour only while they can be seen.
- Day turns to night on the hour, together with growth.
- The host's setting is `Plants:TimeZone`, America/Los_Angeles in `appsettings.json`. The API won't start without one.
