# Specification: Phase 3, A Garden

Version 1.6.3 · Status: **Approved** by Colin 2026-12-26 (Q1 B, Q2 D, Q3 B; F16 changed the same day) · Owner: Colin

F14 to F18 were changed on 2026-12-31 (ADR 0041). The program does it; the page follows when the front end lets a flower be tapped.

Choices behind it: `../adr/0034-a-garden.md`, `../adr/0035-places-and-herbarium.md` for how part 1 is built and `../adr/0036-pollen-and-seeds.md` for part 2. It adds to the approved specs of Phases 1, 1b and 2 and keeps the principles in `engagement.md`. Still one gardener.

It is built in four parts, each useful alone: **(1)** twelve places and the herbarium; **(2)** pollen, seeds and families; **(3)** a shrub; **(4)** soil, shade and seedlings that come up by themselves.

## 0. Three questions, answered

Colin chose the recommended option of each on 2026-12-26: **Q1 B, Q2 D, Q3 B**.

A quick simulation of breeding showed that two of today's rules give hidden traits away much faster than Colin asked for ("slowly", and "rare random surprises", 2026-12-09). The third question comes from having many plants.

### Q1. Sticky traps

First annual was given two of the three things that sticky-trap leaves need, and carries the third hidden. That was right for a plant that couldn't have offspring. Pollinated by itself, **one in four of its seedlings would have sticky traps**.

| Option | First annual's own seedlings | Best cross, second generation | For | Against |
| --- | --- | --- | --- | --- |
| A. Leave it | 1 in 4 | 1 in 7 (with Autumn lace) | Nothing to change. A sure first find | The rarest leaf of Phase 1 becomes the most common hidden trait |
| **B. Ask for hairier leaves: 0.80 instead of 0.70 (recommended)** | 1 in 2,500 | About 1 in 90 (with Winter candle) or 1 in 100 (with Summer ember) | A find that takes the right parents and two generations | A second version of the gene catalogue |
| C. 0.85 | about 1 in 10,000 | 1 in 110 (with Winter candle) | Rarer still | Random crosses hardly ever find it |

Plants already alive keep the catalogue they were planted with, so the first plant doesn't change.

### Q2. How often a seed wakes a sleeping trait

Glow, mimicry, touch-closing leaves and the others sleep in every plant. In a branch, one wakes in about 1 in 1,000 plants. For seeds, only the general rate has been set: 1 in 200 for each gene.

| Option | Seeds with a new hidden trait | For | Against |
| --- | --- | --- | --- |
| A. 1 in 200 for each gene, sleeping ones too | About 1 in 22 from a founder. After six generations of random crosses 1 in 4 plants shows one | One rule for every gene | With some 160 plants a year, hidden traits would be everyday |
| B. All sleeping traits together 1 in 1,000 seeds, as for branches. Every other gene 1 in 200 | About 1 in 1,500 to 1 in 300 from a founder. After six generations about 1 in 70 | As rare in a seed as on a branch | A tiny change in height is as rare as a new flower colour |
| C. By the size of the change, 1 in 100 to 1 in 1,000 (Colin's idea), with **each** sleeping trait 1 in 1,000 | About 1 in 200 from a founder. After six generations about 1 in 28 | Small changes are common and big ones rare. A hidden trait turns up sooner | Six sleeping traits add up, and once awake they spread. Later about 6 plants a year show one |
| **D. As C, but the sleeping traits share 1 in 1,000 (recommended)** | About 1 in 1,000 from a founder. After six generations about 1 in 100 | Colin's idea, and hidden traits stay as rare as on a branch: at first one in several years, later one or two a year | Sleeping traits fall outside the range, at about 1 in 5,500 each |

The rates for C and D, for each gene and seed:

| Size of the change | Genes | Rate |
| --- | --- | --- |
| A nudge | Height, timing, hardiness, leaf hairs, and the settings of hidden traits | 1 in 100 |
| A new form, or a piece of a trait that needs two | Flower colour, petals, leaves, glands, pod and stem pieces | 1 in 250 |
| The first of two steps to a sleeping trait, which shows nothing | Shimmering petals, frost patterns and others | 1 in 500 |
| The second step | The same | 1 in 1,000 |
| Waking a sleeping trait in one step | Glow, mimicry, closing leaves, night scent, leaf colours, thorns | C: 1 in 1,000 each. D: 1 in 1,000 together |

About 1 seed in 5 then has some change, as today, but only 1 in 13 has more than a nudge. The figures for C and D assume Q1 B, and those for A and B today's sticky traps. The growth form never mutates, and pace is left out as well, so that no annual turns into something else by chance.

### Q3. Taking out a living plant

Today a living plant can't be thrown away (SPEC §7.4). With one plant for four weeks that was no trouble. With seedlings to choose from, and a shrub that lives for years, it is.

| Option | For | Against |
| --- | --- | --- |
| A. Never | Every plant matters to the end | One place can be blocked for years, and breeders can't select |
| **B. Yes. The page asks first, it is final, and the plant goes to the past plants with its journal (recommended)** | Room for the plants a gardener wants | A plant can be ended by choice |
| C. Seedlings only | Selection stays possible | A shrub can still block a place for good |

The rules below follow the recommended options.

## 1. Part 1: the garden

| # | Rule |
| --- | --- |
| F1 | There are twelve places: eight outdoors, in two rows of four, and four in the greenhouse. Everyone has all of them from the start. A place holds one plant |
| F2 | The plant alive when this part comes keeps its spot, its life and its replay. It gets the first place in that spot |
| F3 | With more than one plant, the page opens on the garden: every plant drawn small in its place, with its name and anything it needs. A tap opens the plant's own page, which stays as it is. With one plant the page still opens on that plant |
| F4 | The greenhouse and the outdoors are two pictures. Weather and the time of day show in each |
| F5 | **Water all** waters every plant that has room for it, not only the thirsty ones: each that is at three quarters or less, the line below which water never overflows (SPEC §4.2). **Feed all** feeds every plant that can take a full feed without having too much. Both say how many plants got some, and stand in each plant's journal |
| F6 | A plant can be moved to any free place, or change places with another. Between outdoors and the greenhouse that counts as a move (Phase 2, R5) |
| F6a | **The greenhouse has a ceiling** (Colin; ADR 0043, 8D), for every plant by its height at that moment. At five sixths of it the gardener gets a notice. At the ceiling the plant gets no taller, nor any new branches after its first flowering; all else goes on and nothing harms it; outdoors it grows on. A plant above it can't be moved in, nor change places with one inside. It is 180 cm high, as the front end measured it (request 0009), so the notice comes at 150 |
| F7 | A dead plant stays in its place, with its cause of death, until the gardener clears it. It is then among the past plants. From part 4 on, one outdoors rots away by itself after two weeks (F39) |
| F8 | Taking out a living plant: as Q3 |
| F9 | Several plants with the same news make one message on a device, such as "3 plants need water". The list of notices names each plant |
| F10 | Seasonal seeds in the drawer can be planted whenever there is a free place |

**Why F5 waters more than the thirsty.** Tried with twelve plants of the seven kinds in the greenhouse. If only plants below the dry line were watered, each would ask at its own time: about 32 times a week. Watering all that have room keeps them in step: **about 3 times a week**, as for one plant today.

### Herbarium

| # | Rule |
| --- | --- |
| F11 | It has a mount for each kind of plant, flower colour, petal form, leaf form and hidden trait the gardener has grown and seen. Each has a pressed specimen of the first plant that showed it, with its name and date |
| F12 | Past plants count, from the first one on |
| F13 | One blank mount stands at the end, always. It doesn't say what is missing or how much |

## 2. Part 2: pollen, seeds and families

### Pollination

| # | Rule |
| --- | --- |
| F14 | **By hand:** the gardener chooses one open flower and puts pollen on it from any plant with an open flower, itself included, wherever both stand. The pod grows on that flower. One that is mostly withered or already bears a pod takes none, but the youngest open flower counts even when it withers (ADR 0041). Flowers that open for the full moon only count as open near it, once that has been found (ADR 0036, B28). It counts as care and stands in both journals |
| F15 | **By insects:** outdoors, in daylight, when it is at least 10 °C and dry. They carry pollen only between open flowers outdoors. Which open flower without a pod they visit, and when, is drawn from the garden's own fixed seed, so it doesn't matter when anyone looks |
| F16 | A plant can bear up to four pods each time it flowers. A pod comes from one pollination, and a flower bears one pod. Cutting spent flowers leaves those with a pod. If a plant has none when its flowers end, it has pollinated itself and bears one on its youngest flower, unless its genes make it reject its own pollen (ADR 0036, Decision 4). Such a plant needs a partner |
| F17 | Each pod has three seeds. Every seed has its own genes: one allele of each gene from each parent, with mutations as in Q2 |
| F18 | A pod on a mutated branch passes on the branch's genes. The branch has two flowers of its own, which the gardener and insects can choose like any other. Two is for the start and stays open (`KNOWN-GAPS.md` G29) |
| F19 | The seven annuals can all be crossed with each other |

### Seeds

| # | Rule |
| --- | --- |
| F20 | Ripe pods can be opened from the seeding stage on, also after a shrub has gone back to leaves or to sleep, and after the plant has died, until it is cleared. The gardener picks which seeds to keep. They go into the drawer and never spoil |
| F21 | A bred seed names its parents, its generation and its date. It says nothing about how it will look, and nothing about its genes is sent to the page |
| F22 | Before the first flower opens, the journal of a bred plant also asks to guess its flower colour |
| F23 | Every plant that reached its seeding stage before this part leaves one pod of its own in the drawer |

### Names and families

| # | Rule |
| --- | --- |
| F24 | Seeds of the same two kinds of parent, either way round, are one **cross** with one name, and so is what is bred within it. A cross with anything else is a new one. The gardener who makes a cross can name it then or change the name later; otherwise it has a made-up name. Its parents stand below it. Offspring of a kind with itself keep its name. A cross made by insects keeps its made-up name until the gardener identifies it in flower, and can then be named |
| F25 | The **family tree** shows a plant's parents and offspring, three generations each way, drawn as they looked in flower. It shows only what could be seen on each plant. A plant that hasn't flowered yet is a bud |
| F26 | A gardener can **name a variety** when a line has come true: two generations in a row, at least five plants in each, all bred within the line, with the same flower colour, petals, leaves and hidden traits. It has to look different from the seven kinds and from the gardener's other varieties |
| F27 | The name goes with its seeds, in quotes after its kind or cross, as botanists write it: Quiet Harbour 'Name'. A seedling that looks different doesn't carry it |
| F28 | A line can come true and still hide a gene. That happens in about 1 of 8 lines that carry one, as with real breeders. The page doesn't warn of it |

### Traits that wait for breeding

| # | Rule |
| --- | --- |
| F29 | Frost-patterned leaves get their drawing and their discovery, by the first frost. They belonged to Phase 2 but can't appear without breeding, and Winter candle now carries half of them |

## 3. Part 3: a shrub

Its genes, looks, numbers and Latin name (a genus of its own) are designed in an ADR at the start of this part, with rates for water and food of its own (W10).

| # | Rule |
| --- | --- |
| F30 | One shrub is always on the seed shelf. In spring there is also a sapling, which has its first weeks behind it (ADR 0018). The first tree is always there too, with a sapling in autumn (Colin; ADR 0043, 10A) |
| F31 | It flowers for the first time after 2 to 3 months and lives for years. It asks for less attention than an annual |
| F32 | Outdoors it rests after a run of cold days, until a run of warm ones (Colin; ADR 0037, 3B): it drops its leaves, doesn't grow, hardly drinks, and frost doesn't harm it. In the greenhouse it never rests |
| F33 | Its needs count only while it is awake. A gardener who is away for a winter loses nothing |
| F34 | It takes one place, and doesn't cross with the annuals: their pollen can be tried and gives no pod (Colin; ADR 0037, S6) |
| F35 | Its journal goes by the year, and its replay takes about as long as an annual's |
| F35a | **A plant can grow on after its first flower** (Colin; ADR 0043, 13 B2). Its genes say what share of its height and nodes it has by then. The rest comes only while it has leaves and no buds, flowers or seeds, so no flower changes its place. It takes the leafy time of 40% of its grown life. Every plant before the first tree is full-grown at its first flowering |
| F35b | **Buds can wait through the winter** (Colin; ADR 0043, 6C). A gene says how much of the leafy time a winter rest stands for: with all of it the plant flowers as it wakes. No plant has it yet |

## 4. Part 4: a garden that looks after itself

Outdoors only. The numbers are found by simulating whole years, and written in an ADR before anything is built.

| # | Rule |
| --- | --- |
| F36 | **Soil.** Each place outdoors has its own, and it remembers how much food and water it holds. Each day it tops up the food of the plant on it, never above full. Feeding by the gardener works as before. The plant's water meter is the moisture of its place, which goes on with the weather when the place is empty. Water moves between neighbouring places until they are equally moist, but only what a place holds above half (ADR 0044) |
| F37 | **Leaves and dead plants** left in place turn into food for that place and its neighbours over some weeks, and cover the ground meanwhile |
| F38 | **Shade and cover** slow drying, by up to half each. A plant in leaf shades the places next to it where something shorter stands, or nothing. Tall woody plants have deep roots, and their own place dries up to 70% slower. Shade never slows growth, because the world only opens and shuts the gate |
| F39 | **Self-sown seedlings.** A dead plant outdoors rots away after two weeks and frees its place, if it isn't cleared before. Seeds the gardener doesn't pick fall when their plant is cleared or has rotted, at most 12 from one plant. They can be picked up from the ground until they come up, and rot after two years. In the growing season the newest 24 can come up in a free place outdoors with moist soil, but never on their own in the greenhouse. The gardener can turn this off for each place |
| F40 | A trait that warns its neighbours can be found from now on: when a plant right beside it outdoors is stressed as a day begins, and it is in leaf and awake itself. Both journals tell of it, and nothing else changes |
| F41 | The gardener stays welcome but not needed. A tended garden flowers more and holds rarer lines. An untended one keeps going where the climate allows |
| F42 | The plants outdoors are worked out together, day by day: at the start of a day the garden settles what each place gets, and each plant then lives that day hour by hour. What a plant got is kept with it, so its replay stays exact, and its life before the first such day stays as it was. G21 stays open only for changes to the plants' own rules |
| F43 | What a garden remembers has a version number, and each influence between plants is a rule of its own, so that roles, pests and helpers can be added later (ADR 0034) |

**The aim for the numbers:** a garden with a shrub and six annuals, sown in spring, tended for three months and then left alone for three years, has at least three living plants on 60 days or more of each year, in 9 of 10 trials in Seattle, Oslo and Singapore. In Phoenix it needs its gardener. (Colin, 2026-12-31; ADR 0044.)

## 5. What doesn't change

- The plant's clock, stress and care rates of the annuals. Until part 4 every plant is still worked out alone.
- The greenhouse stays exactly as it is, in every part.
- Hidden traits stay hidden: in seeds, families, the herbarium and the names.
- No streaks, no speed-ups, no rewards for opening the page.

**Left out:** trees (after the shrub has proved itself), roles, pests and helpers, cuttings, grafting, planting from a shared code and anything with other gardeners (Phase 4), and pollen on the wind (Phase 5).

## 6. Acceptance criteria

| # | Criterion | Proof |
| --- | --- | --- |
| C1 | The first real plant's life and replay are unchanged by each part | Test, and tried on a copy of the real database |
| C2 | Twelve plants of the seven kinds in the greenhouse stay healthy with "Water all" and "Feed all" at most 4 times a week | Simulation as a test |
| C3 | Many plants with the same news send one message to a device | Test |
| C4 | A garden with twelve plants in flower opens within 2 seconds on Colin's phone and scrolls smoothly | Tried on the phone |
| C5 | A garden comes out the same whether it is looked at every hour or once a month, with insects, and later with soil and shade | Random-schedule test |
| C6 | Seeds follow the rules of inheritance: the shares of 20,000 seedlings match the expected ones, and hidden traits stay within the rates of Q1 and Q2 | Test |
| C7 | Nothing the page receives gives away a hidden gene, in seeds, families, herbarium or varieties | Test |
| C8 | Seeds in ripe pods aren't lost when the gardener is away. From part 4 on, those of a plant that rotted away can be picked up for two years, unless they have come up | Test |
| C9 | The shrub lives through a winter without care, and two years of it are worked out in under a second | Test |
| C10 | The aim for an untended garden is met in simulated years | Simulation, kept in the repository |
| C11 | Every part works by keyboard, at phone size and with a screen reader's rules | As in Phase 1 |

## 7. Build order

1. **The garden.** A migration for places and cleared plants, the garden page, care for all, moving, messages together, the herbarium.
2. **Pollen, seeds and families.** The second version of the gene catalogue, inheritance in the core, then a migration for seeds, parents and varieties, pollination by hand, insects, the drawer, the family tree, names.
3. **The shrub.** Its ADR first, then rules for its growth form, winter rest, its drawing.
4. **The self-sustaining garden.** The simulation and its ADR first, then G21, the garden worked out together, soil, shade and seedlings.

Each migration needs Colin's go-ahead for the real database. The open tries of Phases 1 and 2 go on beside it.

## Spec changelog

| Version | Date | Change |
| --- | --- | --- |
| 1.6.3 | 2026-12-31 | Part 4, step 3 is built: F40 and the notice that a plant came up by itself. F40 says when the trait shows (ADR 0044, E13) |
| 1.6.2 | 2026-12-31 | Part 4, step 2 is built: F39, C5 with seedlings, C8 and C10 in Seattle's weather. Left: notices, journal and F40 |
| 1.6.1 | 2026-12-31 | Part 4, step 1 is built: F36 to F38 and F42, with C5 tested for soil and shade. F39 to F41 and the aim wait for the seedlings |
| 1.6 | 2026-12-31 | Part 4 decided (Colin; ADR 0044): F7, F36, F38, F39, F42, C8 and the aim. Not built yet |
| 1.5 | 2026-12-31 | F30: the first tree is on the shelf, with a sapling in autumn (Colin; ADR 0043, 10A) |
| 1.4 | 2026-12-31 | F6a, F35a and F35b: the greenhouse's ceiling, growth after the first flower, blossom in spring (Colin; ADR 0043) |
| 1.3.2 | 2026-12-31 | F14 to F18 built as written (ADR 0041); no rule changed. Small rules T7 to T9 there |
| 1.3.1 | 2026-12-31 | Part 3: Winterwake written in the genes of the plant language (ADR 0039). Which plants can be crossed is a gene, `KIN` |
| 1.3 | 2026-12-31 | F14 to F18: pollen goes to one flower, and its pod grows there (Colin; ADR 0041). Not built yet |
| 1.2.7 | 2026-12-31 | F14, F15: flowers that open for the full moon take and give pollen only near it (Colin; B28 in ADR 0036) |
| 1.2.6 | 2026-12-26 | Part 3 is built. F16: four pods for each flowering, which changes nothing for an annual. F20: pods of a shrub. C9 is met. Small rules N1 to N8 in ADR 0037 |
| 1.2.5 | 2026-12-26 | The shrub's drawing is built; no rule changed. Small rules V1 to V4 in ADR 0037 |
| 1.2.4 | 2026-12-26 | F31 to F33 built in the plant core (part 3, step 1); no rule changed. The numbers measured are in ADR 0037 |
| 1.2.3 | 2026-12-26 | F32: the shrub rests by the weather, not by the season. F34: pollen between genera can be tried (Colin; ADR 0037) |
| 1.2.2 | 2026-12-26 | F25 to F29 built, which completes part 2; no rule changed. How families work is ADR 0036, Decision 6 and B21 to B27 |
| 1.2.1 | 2026-12-26 | F15 and identifying a cross built. Small rules B16 to B20 in ADR 0036; by B19 (Colin) the plant that insects brought the pollen from stays unknown until the cross is identified (F21, F24) |
| 1.2 | 2026-12-26 | F24: crosses have names of their own, given by the gardener or made up (Colin; ADR 0036, Decision 5). F27 follows it |
| 1.1.1 | 2026-12-26 | F14 and F16 to F24 built; no rule changed. Small rules B10 to B15 in ADR 0036 |
| 1.1 | 2026-12-26 | F16: a gene can make a plant reject its own pollen (Colin; ADR 0036) |
| 1.0 | 2026-12-26 | Approved by Colin with Q1 B, Q2 D and Q3 B |
| 0.2 | 2026-12-26 | Q2: Colin's idea of rates by the size of the change, tried and recommended |
| 0.1 | 2026-12-26 | First draft |
