# 0044. Soil, shade and self-sown seedlings

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-31, all as recommended: 1B, 2B, 3B, 4A, 5D, 6A, 7B, 8B, 9B, 10B, 11A and E1 to E14. 2B asks for 60 days, not 80 (Colin, the same day, after "Checked again"). All three steps are built, see the end

Phase 3, part 4 (`docs/spec/phase-3.md`, F36 to F43) asks for a first garden that looks after itself, outdoors only. Its numbers were to be found by simulating whole years before anything is built. This does that, and lists what has to be decided. It answers W17 (soil moisture for each place) and says what becomes of G21 (past lives when rules change).

Settled and not reopened: outdoors only, seedlings only in free places, shade never slows growth, no pests or helpers, no rule names a kind of plant (ADR 0034, 0039).

## What the trials show

![Living plants outdoors in Seattle, Oslo, Singapore and Phoenix, with part 4 and as today](images/0044-left-alone.png)

- **It works.** As recommended, a garden that was tended for three months went on by itself for three years in Seattle, Oslo and Singapore, in all 18 trials of each. Today the same garden is dead within seven weeks.
- **It isn't steady.** In Seattle it has about four plants in spring, one in August, five in October and one in winter. Seeds in the ground wait for rain and for spring, and then it comes back.
- **The spec's aim can't be met in Seattle as it is worded**, not even with the strongest numbers tried. See Decision 2.
- **Phoenix needs its gardener**, as the spec expects. Everything there dies each May.
- **Care stays worth it.** A tended garden in Seattle has about twice as many days with flowers as an untended one (406 against 210 a year, added up over all plants), and seven living plants all year.
- **A garden begun in autumn isn't ready.** Tended only from October to January, it had about one plant left a year later, and in Oslo mostly none. It needs one summer.

**How it was tried.** The plant core as it is, in a throwaway program, with eight places, one Winterwake and six annuals sown on 15 April. Hourly temperature and rain of 2016 to 2024 came from NASA POWER for the middle of each city, and drying was worked out from them. 18 to 24 gardens for each line below, unless it says otherwise. Simplified: food arrives once a day, each plant leaves one to three pods, and two of five seeds are crosses. NASA's figures are averages over a large square, so real gardens can be drier or wetter.

## Decision 1. How much shade and ground cover help

Shade is from taller neighbours in leaf. Cover is from fallen leaves and dead plants. Each takes up to a share off how fast a place dries.

| Seattle, one year | Waterings a year, tended | Winterwake alive after a year alone | Living plants, average of the year alone | Days in flower, alone |
| --- | --- | --- | --- | --- |
| Today | 275 | 0% | 0.1 | 10 |
| A. Gentle: 30% each | 132 | 16% | 2.5 | 134 |
| **B. Middle: 50% each (recommended)** | 59 | 95% | 2.5 | 210 |
| C. Strong: 70% each | 16 | 100% | 2.9 | 260 |

Waterings are counted for each of seven plants. The roots of Decision 3 are in all three, at 30% for A and 70% for B and C.

| Option | For | Against |
| --- | --- | --- |
| A. Gentle | The gardener matters most | In Seattle the shrub, the heart of the garden, mostly dies in its first dry summer |
| **B. Middle (recommended)** | The shrub lives through most summers, and there is still something to water about once a week | A tended garden needs about a fifth of today's watering |
| C. Strong | The safest garden | Watering nearly ends, at 16 a year for seven plants |

## Decision 2. What counts as a garden that looks after itself

The spec says: after a year alone, at least three living plants in 9 of 10 trials, in Seattle and Singapore. The year ends in mid-July, when Seattle is dry. Reached there: 41% with B, 66% with C. In Singapore 100% (8 gardens).

| Option | For | Against |
| --- | --- | --- |
| A. Keep the aim, with stronger numbers | No change to the spec | Even C misses it, and anything stronger makes watering pointless |
| **B. New wording: left alone for three years, it has at least three living plants on 80 days or more of each year, in 9 of 10 trials, in Seattle, Oslo and Singapore (recommended)** | Says what a garden with seasons does, and for longer. Reached in all 54 trials | The garden may look nearly empty on the day somebody comes back |
| C. Count seeds in the ground as living | Simple. Nearly always reached | A bare garden would pass |

## Decision 3. Deep roots

ADR 0043 (T3) left open whether a tree finds its own water.

| Option | For | Against |
| --- | --- | --- |
| A. No such rule | One rule less | With shade and cover at 50%, no Winterwake got through its first year alone in Seattle (8 gardens) |
| **B. The woodier and taller a plant, the slower its own place dries, up to 70% from a height of 1 m (recommended)** | 95% get through the first year and 72% are there after three. It goes by two properties, so it holds for every later plant | Outdoors a grown Winterwake or tree hardly needs its gardener |
| C. As B, up to 50% | In between | 54% after one year, 33% after three |

## Decision 4. Who shades whom

| Option | For | Against |
| --- | --- | --- |
| **A. Every plant in leaf shades the places beside, before and behind it, if what stands there is shorter. From 1 m tall it gives all the shade it can (recommended)** | No kind is named. A tall annual helps a little, and where a plant stands begins to matter | The tree shades no more than Winterwake |
| B. As A, and from 3 m it shades the whole garden | A tree feels like one | In 18 trials over three years it gave no more living plants, and then it doesn't matter where things stand |
| C. Only woody plants | What F38 says by name | Needs a line between woody and not, which ADR 0039 did away with |

## Decision 5. Soil moisture (W17)

| Option | For | Against |
| --- | --- | --- |
| A. Each place outdoors has its moisture. While a plant stands there, its water meter is that moisture, as now; when the place is empty, the weather goes on wetting and drying it (was recommended) | The meter, the care rules and the saved plants stay as they are. Soil stays wet or dry between two plants | Neighbours don't share water |
| B. Moisture of the soil and water in the plant, side by side | Truer. Neighbours could share | Two meters to explain, all care rates to balance again, and past lives would change |
| C. Leave it with the plant | No work | Seeds can't wait for rain, which is what carries the garden through a dry summer |
| **D. As A, and water moves between neighbouring places until they are equally moist (Colin's idea, 2026-12-31; recommended)** | Watering one plant helps those around it, and a bed evens out by itself | A watered plant beside dry ones dries about a quarter faster at first. One more number to keep for each plant and day |

**How D works.** Each day 5% of the difference in moisture moves between two places side by side or one behind the other, and half of that across a corner. What one loses the other gains. Places further away are reached through those between, so distance counts without a rule of its own. A place gives only what it holds above 50%, because dry soil holds on to its water. Example: a plant at 100% among three at 40% gives 7.5 points on the first day, 2.5 to each, where the sun takes about 30.

| Seattle, one year, 24 gardens | Waterings, tended | Winterwake alive after a year alone | Living plants, average of the year alone |
| --- | --- | --- | --- |
| A, no sharing | 61 | 87% | 2.4 |
| 5% of the whole difference | 68 | 29% | 2.7 |
| **5%, only what is above 50% (D)** | 67 | 75% | 2.8 |
| 10%, only what is above 50% | 66 | 62% | 2.8 |

Without the 50% the thirsty annuals drain the shrub in a dry summer. Between A and D the difference is within chance for 24 gardens. The line for A is the same garden as 1B with other chances, so it differs a little from there.

## Decision 6. How the soil feeds a plant

| Option | For | Against |
| --- | --- | --- |
| **A. The soil tops up the plant's own meter a little each day, never above full, as long as it has food. Feeding works as before (recommended)** | The meter keeps its meaning, and the soil can't burn roots | A tended garden needs feeding about 40 times a year instead of 170, for seven plants |
| B. Only self-sown plants feed from the soil | Planted ones need as much care as now | Two plants side by side follow different rules, for no reason one can see |
| C. Food is only in the soil, and the plant's meter goes | One store | Changes every plant's life, in the greenhouse too |

Without any food in the soil the garden doesn't last: no garden in Seattle had three plants after a year. How much there is at the start makes hardly any difference. Both were tried with shade at 60%.

## Decision 7. How long a dead plant stays

F7 leaves it until the gardener clears it. F39 lets it rot away.

| Option | For | Against |
| --- | --- | --- |
| A. One week | The liveliest garden: 2.9 plants alive after a year (at 60% shade and cover) | A gardener on holiday finds it gone |
| **B. Two weeks (recommended)** | Long enough to be seen. 2.6 plants | |
| C. Four weeks | Hard to miss | 2.4 plants. Places stay blocked for as long as an annual lives |

However it goes, it stands among the past plants with its journal and cause of death.

## Decision 8. Where seedlings may come up

Seeds that fell lie in the garden as a whole. On any day in the growing season a free place with moist soil has a chance of 1 in 10 that one of them comes up there.

| Option | For | Against |
| --- | --- | --- |
| A. In every free place, with one switch for the garden | What F39 says | All or nothing: a place kept for a special seed fills up |
| **B. As A, with the switch on each place, on at first (recommended)** | The gardener can keep a place free, or have a wild corner | Eight switches for the front end to show |
| C. In every free place but two | Always room to plant | Two empty places even in a garden left alone |

## Decision 9. Seeds of a plant that has rotted

The spec promises that seeds in ripe pods aren't lost while the gardener is away (C8).

| Option | For | Against |
| --- | --- | --- |
| A. They fall, and can't be picked any more | Simple, and true to life | Breaks the promise |
| **B. They fall, and can be picked up from the ground until they come up. The newest 24 can come up (recommended)** | Nothing is lost except by growing. The pods are stored already | A long list after years alone |
| C. They go into the drawer by themselves | Nothing is lost | Then nothing sows itself |

**Do they rot?** (Colin's question.) Proposed: a seed on the ground that hasn't come up after two years rots and becomes a little food for the soil. Tried with one and two years, the garden did about as well as with seeds that last for ever; with half a year it did worse. So the promise of C8 holds for two years on the ground. Seeds in the drawer, or in the pods of a plant that still stands, never spoil.

At most 12 seeds fall from one plant, those of its last flowering. A Winterwake can bear some 260 in its life, and would otherwise fill the garden with its own.

## Decision 10. Day by day or hour by hour

F42 says that the plants outdoors are worked out together, hour by hour.

| Option | For | Against |
| --- | --- | --- |
| A. Hour by hour | As written | Every plant has to be taken through every hour together. Much of how plants are saved and replayed has to be rebuilt |
| **B. Day by day: at the start of each day the garden settles how much shade, cover, food and shared water each place gets, and then each plant lives that day alone, hour by hour as now (recommended)** | The plant core hardly changes. A visit at any hour gives the same result. Three years of a whole garden took about 0.3 seconds | A plant moved at noon begins to shade the next day |
| C. Each plant alone, with its neighbours as they were at the last visit | Least work | Breaks C5: how often someone looks would change what happens |

## Decision 11. Past lives and replays (G21)

| Option | For | Against |
| --- | --- | --- |
| **A. Keep with each plant what it got each day: how much slower it dried, its food, and the water it gave or got (recommended)** | A replay needs nothing but the plant's own rows. Days before part 4 have none, so every life so far stays exactly as it was | Up to 2,920 small rows a year for a garden |
| B. Work the whole garden out again for each replay | Nothing to store | Slower each year, and needs every plant that ever stood there |
| C. Keep pictures of the past instead of replaying | Nothing can change | Much more to store, and a new way for what works now |

With 10B and 11A the plants' own rules need no new version: shade, cover and roots arrive as slower drying, and food and shared water as two new values of the environment. So G21 doesn't block part 4. It stays open only for a later change to the plants' own rules or to how fast they live. This differs from F42, which expected part 4 to close it.

## Small rules

| | Proposed | Instead |
| --- | --- | --- |
| **E1.** Fallen leaves | A plant gives back three quarters of the food it takes: some each day, more when it drops its leaves for winter, the rest when it dies. Half falls on its own place and half on its neighbours | All of it: food never runs short, and feeding means less |
| **E2.** How leaves rot | Half in six weeks that are warm enough to grow. So leaves of autumn still cover the ground in spring | Three weeks, and little is left by summer |
| **E3.** Clearing a dead plant | What it gives back stays in its place | It is carried away: tidying would starve the garden |
| **E4.** Sowing by hand | The gardener waters the place while sowing, so a planted seed starts moist, as now | It starts in the soil as it is, perhaps bone dry |
| **E5.** Moving a plant | It takes its moisture along, and the place it leaves keeps the same. Food and leaves stay behind | It gets the moisture of its new place |
| **E6.** The first day | Each place starts with a little food and no leaves. An empty one is moist | Empty soil: no difference after a few weeks |
| **E7.** A seedling comes up | One line in the list of notices and in its journal. Nothing on a device | A message for each: about 20 a year |
| **E8.** Its needs | Shown on the page. Messages to a device only once the gardener has cared for it or named it | As for every plant. A garden left alone would call all summer |
| **E9.** Family | It has parents, generation and cross like any bred seed, and counts for varieties. Another parent brought by insects stays unknown until identified | It counts for nothing |
| **E10.** Empty places | They dry half as fast, as there are no leaves to drink. This is the number the sleeping shrub has | As fast as with a plant |
| **E11.** When a seed comes up | Soil at least 60% moist, in the growing season | At any moisture: nearly half as many seedlings again, and twice as many die of thirst |
| **E12.** Sticky traps (`CARN`) | They go on finding poor soil everywhere, as now | They follow the food in the place. In a garden that feeds itself the soil stays about two thirds full, so the traps would find little poor soil and mostly stop working, in the gardens where they are meant to be a find. Better with roles and helpers later |
| **E13.** The trait that warns neighbours (`WRN`, F40) | Found when a plant beside it becomes stressed while it is awake itself. It then stands in both journals, and changes nothing else | It also protects the neighbours: a new rule to balance |
| **E14.** Living plants taken out | They leave nothing behind, and their seeds fall | As when they die |

## What it takes

- **Migration 0026:** a table for the soil of each place (moisture, food, leaves, the switch, and the day it is worked out to), one for what each plant got each day, one for the seeds in the ground, and the moisture a self-sown plant started with. It waits for Colin's go-ahead, as always.
- **`rules/garden-rules.json`** gets the numbers, each influence on its own (F43). Each kept day names the version.
- **Plant core:** two new values from the environment, the food from the soil and the water from or to the neighbours. Every life so far comes out the same, and a test keeps it so.
- **Catching up:** the garden goes forward a day at a time, with insects in the same round, because this year's seedlings bear next year's pods. This is the largest piece of work.
- **The simulation** becomes a test (C10), with the weather of the trials beside it.
- **Front end:** it will want each place's moisture, leaves, food, seeds and switch. Only new fields, in a request once this is accepted.
- **Spec:** F7, F36, F38, F39, F42, C8 and the aim get the wording that is chosen.
- **One-person test:** no new service, dependency or job.

**Order, each with its own pull request:** (1) soil, leaves, shade and roots, with the migration; (2) seeds in the ground and seedlings; (3) notices, journal and the warning trait. G29 (flowers on a mutated branch) and G30 (mixing hues) don't touch any of this and stay open.

## Checked again with everything together (2026-12-31)

The trials above changed one thing at a time, before water was shared and seeds rotted. After Colin's decision all choices were tried together, over three years and with twice as many gardens (36 for each city). Oslo and Singapore do as well as before. **Seattle does less well than the 18 gardens above said:** there 83% of the gardens have three living plants on 80 days or more of all three years, not 9 of 10. Winterwake is alive after three years in about 4 of 10, not in 7 of 10. Without shared water it is 80% and 5 of 10, so the earlier figures were mostly luck.

| Option | Seattle, all three years | Waterings a year, tended | For | Against |
| --- | --- | --- | --- | --- |
| **A. Ask for 60 days instead of 80, and keep 50% shade and cover (recommended)** | 97% | 67 | Care keeps the worth that 1B gives it | A lower aim |
| B. Keep 80 days, with 60% shade and cover | 100% | 37 | A livelier garden when left alone | Nearly half the watering goes |

**Colin chose A** (2026-12-31). Oslo and Singapore reach both. The picture at the top shows the 18 gardens of the first trials.

## Recommendation

**1B, 2B, 3B, 4A, 5D, 6A, 7B, 8B, 9B, 10B, 11A**, with E1 to E14.

## Decision

**Accepted by Colin, 2026-12-31, all as recommended.** 5D is Colin's own idea.

## As built: step 1 (2026-12-31)

Soil, leaves, shade, roots and shared water, with migration 0026. What the decisions left open:

- **When a day starts:** at midnight by the sun at the gardener's place.
- **The first day:** the soil starts when the program first looks at a garden with a place. Its plants get nothing from it until the next midnight, and nor does a plant that comes outdoors during a day.
- **Given at once:** food and shared water arrive in the first hour of the day, before the gardener does anything. A visit within that hour sees part of it.
- **The gardener can still overdo it.** "Feed all" and "Water all" skip who has no room, but feeding one plant that the soil has just filled burns its roots, as too much food always did.
- **Leaves that fall for the winter** become food by three quarters too, as E1 says. The trials had let all of it count, so step 2 has to check the aim with it.
- **An empty garden goes on as well.** A minute after midnight the program settles every garden, so that its soil has the real weather.
- **Two migrations, not one.** The table for seeds in the ground, the switch for each place and the moisture a seedling starts with come with step 2, so that nothing is in the database before something uses and tests it.
- **Checked:** two gardens with the same care, moves, a changed place and a plant taken out come out the same to the last digit, whether someone looks several times a day or hardly ever. Every replay is exact. In Seattle's weather of 2016 to 2023 seven tended plants need about 55 waterings a year in place of 275.
- **Left alone, a garden still dies**, only later: its plants live about eight times as many days. Winterwake doesn't get through a dry summer by itself either. In the trials it was the seedlings around it that shaded it. They come with step 2.

## As built: step 2 (2026-12-31)

Dead plants that rot, seeds on the ground and seedlings, with migration 0027. What the decisions left open:

- **Once a day:** at the start of a day the garden first looks who has rotted and what comes up, and then settles the soil. A seedling belongs to the garden from its first hour.
- **Insects come first.** A plant's pods are complete before its seeds fall, so the garden is saved and read again on a day when something changes.
- **Only ripe pods drop seeds,** those of the last flowering that is over. What a shrub still bore from earlier years is lost when it goes, as Decision 9 limits it to 12.
- **The greenhouse stays as it was.** Nothing rots or falls there, and the seeds left in the pods of a plant that is cleared are lost.
- **Older seeds than the newest 24** lie there and can be picked up, and count again once newer ones are gone.
- **A seed that rots** gives its food to all eight places alike.
- **E8 is built already:** what came up by itself sends nothing to a device until the gardener names it or cares for it. Its notices are in the list. Otherwise this step would have called all summer.
- **The aim is met.** With everything as built, winter leaves at three quarters included, 34 of 36 gardens in Seattle's weather of 2016 to 2023 had three living plants on 60 days or more of each of three years alone (94%; the trials said 97%). It is a test now. Oslo and Singapore reached it easily in the trials and weren't tried again.
- **Speed:** a year away with about 50 seedlings is caught up in about 7 seconds. In daily use it is one day at a time.

## As built: step 3 (2026-12-31)

Notices, journal and the warning trait, with migration 0028. What the decisions left open:

- **E7:** the notice comes when the seedling shows, not when its seed stirs in the ground, and takes the place of "has sprouted". So it is one line, of a kind that exists already, and a seed that dies before that is no news. The journal tells both.
- **No notice when a dead plant has rotted away.** Its death was news already. It stands among the past plants, marked as rotted.
- **E13, when:** the garden looks at the start of each day, as for the soil, so that it doesn't matter who looks. Stress that is over by midnight isn't noticed. "Beside" is as for shade: side by side, or one behind the other. A plant that sleeps isn't stressed. In the greenhouse, and without a place on the map, there are no such days, so the trait isn't found there.
- **E13, kept:** which neighbour was stressed is kept with the plant's day, for every plant, so replays find the trait on the same day again. If more than one is stressed, it is the first by place, and only that one's journal tells of it.
