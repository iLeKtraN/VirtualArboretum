# Known Gaps

Open questions, unknowns, risks and deliberate omissions. When a gap is closed, move it to the Closed table with where it was resolved.

## Open: Phase 1 (single-plant spec)

| # | Gap | Blocks | Notes |
| --- | --- | --- | --- |
| G10 | Email sending: which SMTP relay, which sending domain (SPF, DKIM), how addresses are verified (needs auth) | Email notices | ADR 0016 |
| G20 | Nobody is told when the API or the whole computer is down; the page not opening is the only sign. An outside service could tell (ADR 0027, option 1C). Failed backups are covered | Hosting | ADR 0026, ADR 0027 |
| G21 | A new rules version, a change to the environment or a new compression factor would change how a past life is worked out again. Before the first such change, record per plant when it takes effect. ADR 0044 keeps what neighbours and soil do to a plant with the plant, day by day, so that part 4 of Phase 3 changes none of these three | Phase 1b | ADR 0028 |
| G29 | How many flowers the mutated branch bears. Two for the start (Colin, 2026-12-31), to be looked at again when the first large shrub or tree shows too few. It could grow with the plant's size, or follow the branch's tips. The first tree shows it: 2 of 120 flowers on a branch of 4 m. Two for now, then one for every 15 flowers as a small step of its own (ADR 0043, 11A, accepted) | Nothing | ADR 0041, T3; ADR 0043 |
| G25 | One genetic language in place of annual, shrub and tree (Colin, 2026-12-30): version 1 is agreed, and the plant core and the API have it (2026-12-31). Open: the first tree, and the front end's drawing (request 0005) | Trees, new drawing | ADR 0039, `contract/plant-language.md` |
| G30 | A hue is a circle, but a plant of two parents gets the plain mean of both: 350° and 10°, both red, would give 180°, a green. Harmless while every plant has the same hues. Settle it with the first plant of another leaf or bark colour. Until then founders keep their hues within half a circle of their relatives' (ADR 0043, 12A, accepted) | Leaf and bark colours | `contract/plant-language.md`, section 5; ADR 0043 |
| G31 | Every plant has its full height and all its nodes at its first full bloom. One with a single stem, such as the first tree, then looks the same for the rest of its life. A gene for growth in height after the first flower would need code in the plant core and a catalogue version; new nodes too would change two sentences of the shared language, not its formulas | Nothing | ADR 0043, 13 B2 (accepted; the plant core can do it, and the first tree will be the first to use it) |
| G33 | On very mild coasts the seed shelf keeps tropical seasons. `SeedCalendar.For` lets rain settle the seasons where the warmest and coldest month differ by less than 5 °C, which was meant for the tropics. Carmel in California has 4.5 °C, and Santa Barbara and Shelter Cove are just above 5. A gardener there would get spring seeds when the rains come, in late autumn. The wild isn't affected: its seasons are in the regions' files. A likely answer is to ask for rain only within 23.5° of the equator, as the program for regions does | Nothing; seeds for guests on those coasts | ADR 0030, ADR 0046 |
| G34 | Two senders of notices at the same moment can block each other (a deadlock): `PushStore.TakeAsync` reads through all of `notice_delivery` when it looks for the same news, so each waits for a row that the other holds. Seen once in a full test run, in `ManyPlantsAndTheSenderDoNotGetInEachOthersWay`. One running API has one sender, so it should not happen in use. Likely answer: make that query seek by its device and the due index | Nothing; a test that fails now and then | ADR 0016 |
| G35 | Everybody's greenhouse has its day and night by one setting, `Plants:TimeZone`. Right along the west coast of North America, give or take an hour, and wrong for a guest far away. Later each new garden can get a clock of its own, fixed when it begins, without changing the old ones (4C) | Guests in far time zones | ADR 0047, Decision 4 |
| G36 | British Columbia no longer changes its clocks since 2026. Linux knows it from its time zone files, which come with the container. Windows turns such places into zones of its own, and whether it tells British Columbia from the rest of the Pacific coast is not checked. If not, hours in a frost notice are one off there in winter. The separate PC runs the program in Linux containers, so look there with a guest's place | Nothing while only the main PC serves | ADR 0047, Decision 4 |
| G38 | If a backup is restored, a garden that was removed since is removed again, but somebody who only **asked** to leave since that backup is back as if they hadn't, with their garden perhaps open. They have to be told after a restore, and ask again | Nothing. With a backup each night it is a day at most | Found while building ADR 0047 step 3 |
| G37 | The garden's own answer no longer waits while another gardener's plants are being saved. Some lists still can, because SQL Server may read past plants of others to find one's own: the family page, the herbarium, the seed drawer and the help for guesses. They wait for a moment and then answer, so nothing goes wrong, but with ten gardeners it may be felt | Nothing. Look at it if a page feels slow | Found by the test of ten gardens, ADR 0047 step 2 |
| G39 | The list of parks tells in which zones somebody lives, since the parks of a zone begin with its first gardener and everybody can look (ADR 0051, 4B; before, it told the region). In the 3 of 17 zones with one open region it still tells the region. With few gardeners others may guess who. It tells neither how many nor where. A way out: all 64 parks begin at once, and most would live where nobody is | Nothing while all guests know each other. Colin's choice before strangers come | ADR 0050, step 1; ADR 0051 |
| G40 | A living park that stood still for a year takes half a minute to catch up, and its first visitor would wait. `ParkWatch` does it when the program starts, so that happens only right after a long break | Nothing. Look at it if the program was off for months | ADR 0050, step 1 |
| G41 | Two gardens or parks that each save several new genomes at the same moment can block each other (a deadlock): `WHERE NOT EXISTS ... HOLDLOCK` on `dbo.genome` locks the gaps between hashes until the transaction ends. The database then stops one of them, nothing is half done, and the next look or the hourly round does it again. Seen once in a full test run, in `AGardenThatSowsItselfDoesntMindWhoIsLooking`, between a park and a garden. Likely answer: save genomes in a short transaction of their own, or try again after a deadlock | Nothing; a test that fails now and then, and rarely an error that goes away on trying again | ADR 0053, full test run |

## Open: World layer (Phases 2–5, deferred)

| # | Gap | Phase |
| --- | --- | --- |
| W2 | How do a home garden and a gardener's current location relate when travelling? ADR 0051 (3D, accepted) lets a traveller say "I'm here" for a day to water a park of their zone, without moving the garden. Open: whether it should also let them gather wild finds there | 2/5 |
| W4 | Does carried seed need to suit the destination's climate? | 5 |
| W5 | Does the weather model run on coarse hexes at a fixed tick, from a fixed seed for replay? | 5 |
| W18 | Many places and the free limits of Open-Meteo (Colin, 2026-12-31). It counts hexagons, not gardeners: about 9 calls a day for one that is looked at often, up to 37 for one left for months, assuming that places in one request count one by one. 10,000 a day last for about 1,000 or 270 hexagons. The 600 a minute come first, at about 250, since all are asked for at once: then split the request into batches, and ask far back only where it is needed. The free service is for non-commercial use; otherwise a paid plan, or running their open-source server. When a limit is hit, weather is made up | 4 |
| W19 | A made-up glade stands within 30 km of the middle of its region, which can be at sea. Only one of the 64 open regions needs glades, Central Coast Regional District, and its middle is inland. Look at the map when opening one on a coast with fewer than three parks, and leave it closed or add a park by hand (ADR 0046) | 4 |
| W11 | The stored life average is rounded to 6 places, so in a very long life small changes stop moving it: after two years a change in stress below about 0.01 no longer registers. Annuals are tested and unaffected. Does a tree need a more precise average? (ADR 0015) ADR 0043 (proposed) finds it harmless up to about 100,000 hours awake, which the recommended tree stays under | 3 |
| W12 | Endgame goal proposed by Colin, 2026-12-25: a mature garden that waters and feeds itself, so that the gardener tends it by choice. Needs an ADR before Phase 3: rain (weather is Phase 5 now; a simple local rain could come earlier), shade and mulch slowing drying, fallen leaves and dead plants feeding the soil, self-sown seedlings, and plants with roles. Plants that affect each other must be caught up together, garden by garden | 3 |
| W13 | Could self-sustaining gardens (W12) be living parks and hotspots, and what if visitors take too many seeds or cuttings? A thought from Colin, 2026-12-25, not a decision. ADR 0018's finds are generated and taking one removes nothing (3B, 4C), so a living park would be a second kind beside them. Idea to weigh: only a park's surplus can be taken, taking slows as it thins, and visitors can help it recover. Cuttings don't exist yet. ADR 0045: one living park in each region as the last part, simulated first | 4 |
| W15 | Naming crosses found on visits (Colin, 2026-12-26): whoever first identifies an unknown cross in a park or another place that no gardener owns may suggest its name. In an owned garden nobody but its owner may name it, even if the owner hasn't yet. The official name is settled by a **community poll** (Colin's idea, so that no unsuitable name becomes permanent): open for a set time, valid only with enough votes, such as a share of the active gardeners, and announced in the notices. Until then, and if too few vote, the made-up name stays. Suggested, not decided: names in a garden stay local and only crosses in parks get an official name, because the seven kinds make only 21 first crosses; a name that won is final. To settle: visits are read-only (settled), so where finds, votes and names are kept; how long and how many votes; who counts as active; who may suggest names, and how an unsuitable suggestion is taken off the ballot, since the poll itself shows it to everyone; one notice for several polls. ADR 0045: the poll comes with the living park, once five gardeners are active. Colin, 2026-12-31: the finder is credited and names it first, the poll determines the final name | 4 |
| W16 | Pollen from outside the garden, by wind, migrating birds or insects from afar (Colin, 2026-12-26, an idea, not decided): identifying such a cross could find that its other parent is no plant the gardener knows, so that it stays unknown until they grow or see that kind, or until others help to identify it. To settle: insects fly only between the garden's own plants now (F15); which plants outside give pollen and how often; a cross whose other parent isn't in the garden can't be stored yet; whether knowing a kind means having grown it or having seen it on a visit; how others can help without naming a cross in someone's own garden (W15). ADR 0045 (5D): from wild plants and from open gardens of the region, but more from the gardener's own garden than from those; part 4 settles the details: ADR 0049, accepted. Wild pollen is built; pollen between gardens waits | 4 |

## Unconfirmed assumptions (from stubbing the docs)

| # | Assumption | Made in |
| --- | --- | --- |
| A4 | xUnit, Conventional Commits, forward-only numbered SQL migrations (SQL naming settled by ADR 0005; runner settled by ADR 0006: DbUp) | AGENTS, DEPLOYMENT |
| A7 | `docs/HANDOFF.md` replaces the handoff's planned `PROJECT-STATUS.md` (a status file uploaded periodically that outranks chat) | HANDOFF |

## Risks

| Risk | Mitigation |
| --- | --- |
| Scope creep from later phases into Phase 1 | AGENTS rules; spec scope section |
| Always-on infrastructure exceeding one-person capacity | Prefer lazy evaluation; single-process host |
| Location cheating undermining regional play (GPS spoofing is the main way to cheat) | Deferred to Phase 2; record decision in an ADR |
| Phases 4 and 5 exceed one-person capacity | Re-scope them against the constraint when reached, not now |

## Deliberate omissions

- No authentication design beyond a single gardener in Phase 1.
- No multi-user, sharding or weather design until their phases.

## Closed

| # | Gap | Resolved in | Date |
| --- | --- | --- | --- |
| W17 | Each place outdoors keeps its own soil moisture, apart from the plant, and neighbours share water. Built (migration 0026) | ADR 0044 | 2026-12-31 |
| G28 | A tap acts on one flower: how pruning, insects and the number of pods go with it. Built (migration 0023) | ADR 0041 | 2026-12-31 |
| G32 | How tall a seed packet says a plant gets: a range, rounded outward, for every seed, and whether it grows on after its first flower | SPEC §6.5 | 2026-12-31 |
| G27 | Flowers that open for the full moon only take and give pollen only while they are open | ADR 0036, B28 | 2026-12-31 |
| G24 | Eight looks that bred plants can have were found but not sent to the page. They are sent now; the front end draws them | `contract/requests/0002-eight-new-looks.md`, SPEC §6.3 | 2026-12-31 |
| G26 | Deadheading brings new buds, as a default for every plant. How many becomes the gene `NBD` with the genetic language (G25) | ADR 0040 | 2026-12-31 |
| G22 | A neglected plant got shorter and lost leaves without being cut: growth now stays (migration 0022) | ADR 0040, SPEC §6.1 | 2026-12-31 |
| G23 | Pruned flowers were open again: they are gone, and `flowers.pruned` counts them | ADR 0040, `contract/` | 2026-12-31 |
| W14 | Frost-patterned leaves had no drawing or discovery | Built with families, ADR 0036 Decision 6f | 2026-12-26 |
| G1 | Compression factor | ADR 0002, SPEC §2.1 | 2026-12-09 |
| G2 | Ageing while away | ADR 0001, SPEC §2.2 | 2026-12-09 |
| G7 | Novel traits mechanism | ADR 0004, SPEC §3.2 | 2026-12-09 |
| G6 | Genome encoding; who edits (designers only); planting from code (moved to W6) | ADR 0003, SPEC §3.2 | 2026-12-09 |
| G3 | First genome's genes, fantasy traits, latent and compound novel traits. Follow-ups: soil nutrients on the environment port (A5); `VIG`, `DRT`, `NUT` feed G4 | ADR 0007, SPEC §3.2 | 2026-12-10 |
| G4 | Care and neglect: water, feed, prune; stress bands; death final. Shelter deferred to the Phase 2 spec; port gains evaporation (A5) | ADR 0008, SPEC §4 | 2026-12-10 |
| A6 | Life cycle stage list: six stages, separate alive/condition/dormancy axes, `GF` growth form locus. Follow-up: port reports flowering season and winter from Phase 2 (A5) | ADR 0010, SPEC §3.3 | 2026-12-10 |
| G8 | `dbo.schema_version` journal timestamps are local `datetime`, not UTC: accepted as DbUp-owned tooling metadata, exempt from ADR 0005's UTC rule | ADR 0006 | 2026-12-10 |
| A9 | Source control: git (SHA-256), private GitHub repo `iLeKtraN/VirtualArboretum` | HANDOFF session log | 2026-12-10 |
| G9 | Notices in Phase 1: in-app and web push now, email after G10; areas and other gardeners in Phases 3 and 4 | ADR 0016, SPEC §1, §8 | 2026-12-10 |
| A5 | Environment port contract: seven values (daylight worked out from the sun), bound to a place by the host, past answers fixed. Follow-ups: base drying rate, poor-soil line and full-moon window go to G11; frost and winter join in Phase 2 | ADR 0019, SPEC §5 | 2026-12-22 |
| G11 | Care and stress rates: formulas and starting values in a versioned rules file. Resurrection, rebloom, glow, sports, milestones and the moon window were not modelled; check them when the core is built. Follow-up: W10 | ADR 0020, SPEC §4.2 | 2026-12-24 |
| G14 | Three care details, confirmed by Colin: deadheading after flowering has ended only tidies; a rebloom lasts half as long as the first flowering including any deadheading; `recovered` is recorded at each improvement of a band, with from and to | Colin, on PR 10; `PlantWalk` | 2026-12-24 |
| G12 | Touch-closing leaves are discovered by the first tap that closes them, recorded as the care action `touch` | ADR 0021, SPEC §3.2 | 2026-12-24 |
| G13 | Details of a catch-up: care in the hour before life starts counts; care at or after the checkpoint is read; `next_event_at` is the end of the event's step | ADR 0022, SPEC §8 | 2026-12-24 |
| G15 | One living plant at a time in Phase 1. A new seed can be planted once the plant has died; past plants stay viewable with their history. Ended with Phase 3, part 1 (twelve places) | Colin, SPEC §1; ADR 0023, SPEC §7; ADR 0034, 0035 | 2026-12-24 |
| A2 | ASP.NET Core minimal APIs as the host | ADR 0023 | 2026-12-24 |
| G16 | A gardener may name their plant, up to 40 characters, optional | Colin, SPEC §7.4, migration 0011 | 2026-12-24 |
| G5 | How the plant is drawn: by code in the browser, as SVG, in a botanical illustration style | ADR 0024, SPEC §6 | 2026-12-24 |
| G17 | What a seed says before planting: a packet worked out from the genes that show | ADR 0024, SPEC §6.5 | 2026-12-24 |
| G18 | The fixed day follows a time zone set on the host (`Plants:TimeZone`, America/Los_Angeles) | ADR 0024, SPEC §6.6 | 2026-12-24 |
| A3 | Front end: TypeScript and Vite, plain CSS, no framework | ARCHITECTURE | 2026-12-24 |
| G19 | Plants with the same genes differ a little in height, flowering day and lifespan (5%), from their own seed and not inherited | ADR 0025, SPEC §3.2 | 2026-12-24 |
| A8 | Hosting: Colin's main PC while developing, then a separate PC Colin has; reached with Tailscale; in containers. Open: what that PC has inside, and Linux or Windows on it | ADR 0026 | 2026-12-25 |
| A1 | The stack: self-hosted .NET 10 and SQL Server 2025, no cloud-only services | ADR 0026 | 2026-12-25 |
| W7 | Seasons in the tropics and near the poles: each zone has those its own usual temperature and rain give it | ADR 0029 | 2026-12-25 |
| W9 | The first shrub is Winterwake: always on the shelf, rests by the weather, flowers in flushes for about 4 years awake, and accepts its own pollen | ADR 0037 | 2026-12-26 |
| W10 | How fast plants use food: by the day of the world, less for woody ones. A fast tree no longer starves | ADR 0039 P1 | 2026-12-31 |
| W1 | A region is an H3 hexagon of size 3, about 120 km across. Empty regions aren't merged | ADR 0045 | 2026-12-31 |
| W3 | Nobody's place is checked: every region gives the same, so a false place gains next to nothing | ADR 0045 | 2026-12-31 |
| W6 | Shared codes are never planted, since a code holds every hidden gene and can be copied. Gardeners give real seeds | ADR 0045 | 2026-12-31 |
| W8 | Wikidata lists far more than enough parks where people are likely to live (548 in Seattle's region). Of 36 random regions on land 13 had three or more and 14 none, so made-up glades are needed, and a program chooses among the rest | ADR 0046 | 2026-12-31 |
| W20 | The seed drawer has no end: seeds can be given to others, and one can be let go | ADR 0048 (8B), request 0023 | 2027-01-01 |
