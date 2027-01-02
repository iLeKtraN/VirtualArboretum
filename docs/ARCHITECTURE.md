# Architecture

Version 0.62 · Draft · Phases 1 to 3

Items marked **(Assumption)** are proposals made while stubbing this document. They need Colin's confirmation or an ADR before they are treated as settled.

## Principles

1. **One person can build, run and maintain it.** This outranks every other principle.
2. **Ports and adapters.** The plant core knows nothing about where it lives. Everything outside it is reached through the environment port.
3. **Determinism in the core.** Time and randomness are injected, so a plant's life can be replayed exactly in tests.
4. **Self-hosted, no cloud-only dependencies.**

## Settled decisions (do not relitigate)

Copied from the original handoff (2026-11-25); they came out of the November 2026 exploratory conversation. They are not reopened without a reason, and changing one requires an ADR that records it.

| Area | Decision |
| --- | --- |
| Starting slice | A single plant through a full life cycle, outside any shared environment, with gardener interaction |
| Time | Plant life cycle compressed by one global factor plus an inheritable pace gene (ADR 0002, 2026-12-09); real-world seasons and day/night follow the gardener's approximate location |
| Clock model | Two clocks: a real-time world clock (seasons, day/night) gates a compressed biological clock (rate of maturation) |
| Ageing model | Lazy, path-independent catch-up from a checkpoint on a fixed world-time grid; predicted next event plus a small in-process job for notices (ADR 0001, 2026-12-09); one-hour UTC grid, care from the start of its step, row lock on every write, versioned rules file (ADR 0017, 2026-12-19) |
| Notices | In-app and web push (Phase 1), email later; kinds with category and fixed level; subscription rules, most specific wins; `notice` plus `notice_delivery` outbox sent in-process via `System.Threading.Channels`, no external broker (ADR 0016, 2026-12-10) |
| Genome | Present from the first plant; genetic principles applied loosely, with room for fantasy traits |
| Genetics shape | Simple dominant/recessive traits for discrete features, blended traits for continuous ones, a small mutation rate, fantasy traits inherited by the same rules. Amended by ADR 0004 (2026-12-09): latent novel traits switched on by rare mutation (including somatic sports), compound traits from combinations of alleles (repurposing), and mutable parameters on novel traits |
| Genetic language | No kinds of plants: each property has its own gene, and no gene, rule, formula or field names an annual, shrub or tree. The page gets the genes that show, never the whole genome. Both teams share the formulas and change them together (ADR 0039, 2026-12-30; built in the plant core 2026-12-31 with rules version 4 and catalogue version 3) |
| Genome encoding | Two readable locus strings (one per parent) with a data-defined gene catalogue; compact checksummed share code; designers edit (ADR 0003, 2026-12-09). Catalogue: one reviewed file per version, loaded by the migration runner into immutable tables; each genome references its catalogue version; the core reads the file only (ADR 0012, 0013, 2026-12-10) |
| Environment port | Read-only; reports only what an accepted rule reads; the host binds it to a place, so the core never holds a location; evaporation is a multiplier (1.0 normal); past answers never change, future ones may (ADR 0019, 2026-12-22) |
| Gardener interface | One gardener with one password; meters, words and predicted needs; the page asks again every minute (ADR 0023, 2026-12-24). "One living plant at a time" ended with Phase 3, part 1 (ADR 0034, 0035) |
| Drawing the plant | Drawn by code in the browser as SVG, in a botanical illustration style, which now holds for the Journal, while the front-end team designs the garden's drawing (ADR 0038, 2026-12-30); the server sends only what can be seen; the fixed day follows a time zone set on the host (ADR 0024, 2026-12-24) |
| Growth | What has grown stays: poor care stops growth, and only dying or cutting takes size away. Pruned flowers are gone and counted, and new ones follow. Kept in three columns beside the state (ADR 0040, 2026-12-31, migration 0022) |
| Single flowers | Pollen goes to one flower and its pod grows there: one pod a flower, four a flowering. Cutting spent flowers leaves those with a pod (ADR 0041, 2026-12-31, migration 0023) |
| Sky at the place | Clouds, wind, humidity and visibility come with the forecast, for the present hour and only for the eye: not stored, never made up. The place's time zone is asked once and kept, only for a clock (ADR 0042, 2026-12-31, migration 0024) |
| The first tree | Goldenbough, *Hibernanthus aureus*: one trunk, 8 m, related to Winterwake. It flowers at a share of its size and grows on between flowerings. The greenhouse has a ceiling, by how tall a plant is now and never by its kind (ADR 0043, 2026-12-31) |
| Two teams | The front end owns `web/` and all drawing; the back end owns the rest. They agree in `contract/`: meaning, real sample answers that both sides check, and requests as small pull requests (ADR 0038, 2026-12-30) |
| Hosting | Colin's own machines, in containers, with SQL Server Express; private to the gardener's devices through Tailscale (ADR 0026, 2026-12-25) |
| Place, seasons and weather | From Phase 2 a gardener's place is only the number of an H3 hexagon (size 4, about 45 km), worked out on the device. Real weather is fetched once per hexagon and kept; missing hours are made up from its climate, so nothing stops when a service does. A plant is outdoors or in a greenhouse with Phase 1's conditions (ADR 0029, 2026-12-25) |
| A garden | From Phase 3 a gardener has twelve places, eight outdoors and four in the greenhouse. Pollination by hand anywhere and by insects outdoors; a bred seed tells only its parents. Plants affect each other only through pollen until the last part, which adds soil, shade and self-sown seedlings outdoors and works the garden out together. One shrub; trees later (ADR 0034, 2026-12-26). A plant's place is on the plant, and the herbarium is worked out from replays (ADR 0035, 2026-12-26). A seed's genes follow from its parents and one random seed, under catalogue version 2; it is settled at pollination, and insects are worked out from the plants' lives and the garden's fixed seed, never by a job, with numbers in `rules/garden-rules.json` (ADR 0036, 2026-12-26). Soil, shade and shared water are settled for the garden once a day, and each plant then lives the day alone; what it got is kept with it, so replays stay exact (ADR 0044, 2026-12-31; soil, shade and water built with migration 0026, seedlings with 0027, which neighbour was stressed with 0028) |
| World grid | Hexagonal overlay of the Earth defining large regions with local variance (H3 is the candidate library) |
| Sharding | One arboretum per region; others may visit through a portal but take part only in their own geocentric arboretum |
| Visiting | A visit is read-only: a query against another shard, never a command |
| Weather | Virtual weather, water cycle and global air currents as structured chaos |
| Seed seasons | From Phase 2, seed and sapling availability follows the season at the gardener's approximate location; every window returns, common annuals are always available, collected seed is kept. Saplings start at `vegetative`. Lives in the host, not the core (ADR 0018, 2026-12-22) |
| Wild flora and hotspots | From Phase 4, flora is generated on view and stored only when collected. Minimum density everywhere, hotspots from parks, gardens, reserves and resorts, never from population; equal collecting allowance; collecting is virtual and only in the current region; no coordinates stored; mutation rates never vary by place (ADR 0018, 2026-12-22) |
| Cross-region spread | Pollen can cross hex borders, by wind direction and distance |
| Travellers | Participation follows the gardener's actual location; travellers can bring seed in or carry seed home, acting as pollinators. Seeds of any sort, wild finds included, can also be given to a friend in any region (Colin, 2027-01-01; ADR 0048, 5D, which changes ADR 0045, 3D). Wild seed is gathered only where the gardener is |
| Where gardeners meet | Phase 4 is for people Colin invites, privately through Tailscale. A region is an H3 hexagon of size 3, about 120 km. Gardens are closed until their owner opens them; visits are read-only, and only the owner is told of one. Insects also bring pollen from open gardens of the region and from its wild plants. Shared codes are never planted. Five parts: the wild, gardeners, giving seeds, pollen, a living park (ADR 0045, 2026-12-31). A region's parks are chosen from Wikidata by a program that runs only when a region is added, and each region's wild plants have their own shares of forms (ADR 0046, 2026-12-31). Guests have a name and a password in a small table of our own. A visit saves nothing but its notice and is by the visitor's own time of day. Each gardener has their own clock for days and words, while every greenhouse keeps the one setting. Who leaves is removed entirely, by the one procedure that may pass the locks on the tables (ADR 0047, 2027-01-01; all built). A source of pollen with nothing in flower leaves its share to the others in proportion, a pod keeps a copy of pollen from outside, and gardens exchange pollen only if both gardeners switched it on (ADR 0049, 2027-01-01) |

## Architecture direction

The plant core depends on a single environment port, so the same plant runs unchanged in a test fixture or the full world. This is the ports-and-adapters pattern already used on DaviForm, applied to a living thing.

- Phase 1 builds the core and a fixed test environment.
- The world layer is a later adapter on the same port, so the shared world can grow around the plant without changing it.
- The world clock gates the plant's compressed biological clock but never sets its rate directly.

## System shape

```
            +---------------------------+
            |        Web front end      |  TypeScript, CSS (web/)
            +-------------+-------------+
                          | HTTP/JSON
            +-------------v-------------+
            |      Application host     |  ASP.NET Core (.NET 10)
            |  API, auth, care commands |
            +------+-------------+------+
                   |             |
        +----------v---+   +-----v----------------+
        |  Plant core  |-->|  Environment port    |  (interface owned by the core)
        |  (pure C#)   |   +-----+----------------+
        +--------------+         |
                    +------------+-------------+-------------------+
                    |                          |                   |
          +---------v--------+     +-----------v------+   +--------v--------+
          | Fixed test env.  |     | World adapter    |   | Garden/Region   |
          | (Phase 1)        |     | (Phase 2+)       |   | adapters (3+)   |
          +------------------+     +------------------+   +-----------------+
                          |
            +-------------v-------------+
            |  Persistence (SQL Server) |  db/migrations/
            +---------------------------+
```

## Components

### Plant core (Phase 1)

Pure domain library with no I/O. **(Assumption)** Project name `VirtualArboretum.Plant.Core`.

- **Genome:** genes, alleles, expression (dominant/recessive, blended), mutation, fantasy traits.
- **Life cycle:** stages (`seed`, `seedling`, `vegetative`, `flowering`, `seeding`, `senescent`; ADR 0010) and transitions on biological age. Alive, condition and dormancy are separate axes; perennials cycle back to `vegetative`.
- **Biological clock:** compressed maturation rate, gated by what the environment port reports.
- **Health and care:** effect of water, feed, prune, shelter and neglect on vigour, wilting and death.
- **Phenotype:** derived, observable traits used for rendering.

### Environment port

A single read-only interface owned by the core (ADR 0019, accepted 2026-12-22; meanings and guarantees in `SPEC.md` §5):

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
    public double RainMillimetres { get; init; }               // these from Phase 2 on
    public bool IsFreezing { get; init; }
    public bool SeedsMaySprout { get; init; }                  // true unless said otherwise
    public double? TenDayTemperature { get; init; }            // °C, null where there is no weather (ADR 0037)
    public double FoodFromSoil { get; init; }                  // what the garden gives, 0 without one (ADR 0044)
    public double WaterFromNeighbours { get; init; }           // below 0 if the plant's place gives some away
    public bool IsNeighbourStressed { get; init; }             // by which a plant that warns its neighbours shows it

    public bool IsDaylight => SunAzimuthDegrees is not null;
}
```

### Adapters

| Adapter | Phase | Purpose |
| --- | --- | --- |
| Fixed test environment | 1 | Constant or scripted conditions for tests and the Phase 1 demo |
| World clock adapter | 2 | Seasons and day/night from the gardener's approximate location |
| Garden adapter | 3 | Several plants, neighbours, in-garden pollination |
| Region adapter | 4 | One H3 region as a shard |
| Weather/wind adapter | 5 | Coarse hex weather, wind-borne pollen across borders |

### Application host

Self-hosted .NET 10 (still to confirm) with ASP.NET Core minimal APIs (ADR 0023): sign-in, plant queries, care commands. Phase 1 can run as a single process.

### Persistence

SQL Server, confirmed with ADR 0026. A plant is stored as genome + state + last-evaluated timestamp. Ageing uses lazy catch-up (ADR 0001): the plant stores its state as of a world time plus an append-only care-event log; no scheduler is needed for state. Notices use a small in-process job (`PlantWatch` in the API, once a minute) that advances only plants whose predicted next event is due. The transaction writes `notice` and `notice_delivery` rows, and hands delivery ids to an in-process sender (`PushSender`) over a bounded `Channel<long>` (ADR 0016). Email, once G10 is settled, needs MailKit.

Migrations: forward-only SQL files in `db/migrations/`, applied by `src/VirtualArboretum.Migrations` (DbUp, ADR 0006), journal `dbo.schema_version`.

Dependencies: `dbup-sqlserver` 7.2.0 and `Microsoft.Extensions.Configuration.UserSecrets` / `.EnvironmentVariables` (migrations runner only, ADR 0006), plus a security pin of `System.Security.Cryptography.Pkcs` 10.0.16 over the vulnerable transitive 9.0.11 from `Microsoft.Data.SqlClient` 6.1.4 (GHSA-846f-f764-76mx, GHSA-2fmv-rv2c-59x7). A repo-level `nuget.config` lets `dbup-core` and `dbup-sqlserver` through package source mapping.

`VirtualArboretum.Persistence.SqlServer` (ADR 0022) uses plain SQL through `Microsoft.Data.SqlClient` 6.1.4, the version the runner already gets through DbUp, with the same `Pkcs` pin. `PlantStore` plants, records care and catches up, each in one transaction that locks the plant's row first and also writes the events and the notices they lead to. `GardenStore` and `NoticeStore` read and change what is around the plant. `PlantStore.ReplayAsync` works a life out again from the care log and stores nothing (ADR 0028). `NoteStore` keeps the gardener's notes, the only rows about a plant that can be edited and deleted. `GuessStore` keeps guesses, which never change; what came of them is worked out by the page. `SeedShelf` reads `shelf/seed-shelf.json`, which says which founder is on the shelf in which season and holds the Latin names, and `SeedStore` keeps the seasonal seeds a gardener has taken. `ShelfWatch` in the API tells of new seed (ADR 0033).

`VirtualArboretum.Environment.World` (ADR 0029, 0030) is the outdoors behind the environment port: `Sun` works out the sun above a hexagon, `MadeUpWeather` its weather from the climate, `OutdoorEnvironment` puts them together with the hours that are kept, and `MovingEnvironment` joins the spots a plant has been in. `PowerClimate` asks NASA's POWER service for the climate, once per hexagon. `OpenMeteo` asks for real weather, and `Forecasts` holds the newest in memory until its hours have passed (ADR 0031). `WeatherWatch` in the API decides when to ask. `SeedCalendar` works out when the seasons of the seed shelf begin at a place (ADR 0033). It uses `pocketken.H3` 4.5.0.1 (Apache-2.0) with `NetTopologySuite` 2.6.0 (BSD-3-Clause) behind it, and `nuget.config` lets both through. In the persistence project `PlaceStore` keeps hexagons and climates, and `Surroundings` loads where a plant was and keeps the weather of hours that have passed before a plant lives them.

`VirtualArboretum.Api` (ADR 0023) uses ASP.NET Core's own cookie sign-in, password hasher and rate limiter. Its one package is `Lib.Net.Http.WebPush` 3.3.1 (MIT), with `Lib.Net.Http.EncryptedContentEncoding` 2.1.1 behind it: it encrypts and signs messages for the browsers' push services (ADR 0016). `nuget.config` lets `Lib.Net.Http.*` through. It carries every catalogue and rules file with it.

`deploy/` (ADR 0026) puts the API, the migration runner and SQL Server Express in containers with Docker Compose, and adds one that backs up. Images: `mcr.microsoft.com/dotnet/aspnet`, `runtime` and `sdk` 10.0, `mcr.microsoft.com/mssql/server:2025-latest`, and `node:24-alpine` to build the page. `HostSettings` in the API holds what only the host needs, and there `BackupWatch` tells the gardener when backups have stopped (ADR 0027). No new packages.

Test projects use `xunit.v3` 4.0.4 (Apache-2.0) on Microsoft Testing Platform, chosen in `global.json`; `nuget.config` lets `xunit.*` through. The API's tests also use `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 (MIT). The plant core has no package references, and a test enforces that. `Directory.Build.props` holds the shared build settings, and turns off the SDK's git lookup because the .NET 10 SDK can't read this repository's SHA-256 objects.

### Front end

Strict TypeScript, Vite and plain CSS with custom properties, with no framework (Colin, 2026-12-24). One package reaches the browser: `h3-js` 4.5.0 (Apache-2.0), which works out the hexagon on the device (ADR 0030). The others are for development only: `vite` 8.4.6 and `vitest` 5.1.2 (MIT), `typescript` 7.1.2 (Apache-2.0).

`web/src/drawing/` draws the plant (ADR 0024). `drawPlant` turns the looks from the API into SVG text and reads nothing else, so it can be tested without a browser. `PlantPicture` puts that on the page and moves from one state to the next by drawing the states in between; `picture.css` holds the movement that never stops. `describe` says the same in words. `web/preview/` shows every state without the API.

`web/src/page/` is the page (SPEC §7): `api.ts` makes the requests, `words.ts` holds every sentence worked out from the plant, and `plant.ts`, `planting.ts`, `past.ts`, `signIn.ts` and `dialogs.ts` are what is on screen. `main.ts` chooses between them by the address after `#`. A care request that is sent again after a lost connection keeps its id, so it counts once.

`place.ts` sets the gardener's place, from the device's location or on a map drawn in the page, and sends only the hexagon's number. It loads when it is opened. The map in `world.ts` is made from Natural Earth's public domain data by `scripts/make-world-map.mjs`.

`npm run build` writes the page to the API's `wwwroot` (not in git), and the API serves it from the same address as its requests. `PageFiles` adds a content security policy that allows nothing from elsewhere and no inline scripts or styles, so the drawing sets no `style` attributes.

Notices (SPEC §7.6): `notices.ts` is the list, `noticeSettings.ts` the choices and devices, and `noticeChoices.ts` turns the choices into ADR 0016's rules and back. It offers a level per channel and "always" or "never" per kind; a rule for a category, which the page never writes, shows as its kinds. `device.ts` subscribes the browser and, when the plant is opened, tells the server if the browser has replaced its subscription. `web/worker/worker.ts` is the service worker, built to `/worker.js`: it shows what is pushed and opens the plant on a tap, and keeps nothing for use offline. `app.webmanifest` and the icons, drawn from `icon.svg`, let the page be added to a home screen, which iPhones need before they allow notices.

**Regions (Phase 4, ADR 0046).** `Region` is an H3 cell of size 3, worked out from the gardener's hexagon, so nothing is stored about it. `RegionParks` is an open region: one file in `regions/` with its name, time zone and parks, and it knows when a week begins and which parks count in it. The API reads all of them as it starts and serves the gardener's own as `GET /api/region`. `VirtualArboretum.Tools.Regions` writes the files. It asks Wikidata (data under CC0) for the places and the name, and Open-Meteo for the time zone, and runs only when a region is added. The plant core knows nothing of regions. No new dependency.

**Gardeners (Phase 4, ADR 0047).** `AccountStore` keeps who can sign in and the links that let somebody in, `SignIn` checks passwords and the cookie. The cookie holds the gardener's number and a mark that changes with the password or when access ends, and both are compared with the database on each request. `Gardener` is who sent the request, one for each request; the programs in the background go through all accounts instead. The keeper, Colin, has the one account with `is_keeper`.

**Visits (Phase 4, ADR 0047).** `PlantStore.VisitAsync` works out a garden for somebody else. It goes the same way as the owner's look up to `PlantLife.Advance`, and then stops: it writes no events, notices, checkpoint or weather. It reads in a snapshot transaction (`Work.StartReadingAsync`, switched on by migration 0032), which sees the garden at one moment, holds no lock and waits for none. `HeldBack` compares what has happened to a plant with when its owner last had the garden on the screen, and `PlantLife.ShowVisitor` takes that out of the plant **before** it is drawn. The answer has types of its own (`VisitedGardenView`), so a field added to a plant doesn't reach visitors by itself. `VisitStore` opens and closes gardens, keeps what owners have seen, and writes the notice, the one thing a visit leaves behind.

**Leaving (Phase 4, ADR 0047).** Somebody who leaves is marked in `account.leaving_since`, and after seven days `LeavingWatch` removes them through `dbo.remove_gardener` (migration 0033), the one way to delete from the tables that otherwise refuse it. Their triggers let a row go only while that procedure runs, and only if it belongs to the guest who is leaving; the keeper can't be. A place and its weather stay while anybody else lives there, and so does a genome that something else has. **A new table that points to a gardener or a plant has to be added to the procedure**: until then its foreign key stops every removal, and a test fails. `RemovedGardens` writes the garden's random number to a file beside the backups first, and as the program starts it removes again whatever a restored backup brought back.

**Giving seeds (Phase 4, ADR 0048).** `GiftStore` moves seeds from one drawer to another in one transaction that locks both gardeners, the lower number first. A gift is a row in `dbo.seed_gift`, which is its label, and its seeds are in `dbo.given_seed`. The label is a copy: it points to nothing in the giver's garden but who gave and who bred it, which `remove_gardener` takes off with the names of their plants. A plant sown from it points to it (`plant.seed_gift_id`) and takes its kind, cross, variety and generation from there, as `PlantKind` reads for every plant. A cross or variety that comes with a gift gets a row in the new owner's garden too, with the random number of the first one in `origin_id`, by which it is known again when more of it comes or when it returns home. A seed that leaves a drawer without being sown is marked with `gone_at`, and `was_given` tells the two ways apart. Constraints keep a seed from being both sown and gone.

**Following (Phase 4, ADR 0048).** `FollowStore` keeps who follows whom in `dbo.garden_follow`. A follow counts only while the garden is open and hasn't been closed since it began, which the query reads from `garden_door.opened_at`, so that nothing has to be tidied up when a garden closes. `NewsWatch` looks once an hour and writes each follower at most one notice a day for each garden, by the follower's own day. Two marks in the row say up to when flowers and varieties have been told; flowers go by `garden_door.seen_at`, as for a visitor. A flower shown to a giver is a row in `dbo.shown_flower`, with its picture for the giver's notice.

**Wild pollen (Phase 4, ADR 0049).** `Insects` chooses the source first, by the shares in `garden-rules.json`, and then the plant. A source with nothing in flower leaves its share to the others in proportion. Which wild plants are in flower in an hour follows from the region and the week alone, so the garden comes out the same however often it is looked at. Two dates keep it from reaching back: `garden.wild_from`, when a garden first ran with it, and `open_from` in the file of a region that is added later. A pod with such a parent has no `pollen_plant_id`, and a row in `dbo.outside_pollen` with the parent's genes, kind, region and week. What the gardener is told of it goes by whether the cross is identified, in one place for all answers (`PlantKind.ReadOutside`). `dbo.seen_kind` lists the kinds a gardener has only looked at; those grown or found are read from the plants and finds.

**The living park (Phase 4, ADR 0050).** A park is a row in `dbo.gardener` without an account, whose place is the hexagon in the middle of the region, and a row in `dbo.park`. So everything that works out a garden works out a park too, and nobody can sign in to it. What is different is in `PlantStore.Park.cs`: how it is sown, the stream and the seeds that blow in (both on Mondays, by the park's own calendar), and watering a bed. Its 32 places are rows of `garden_place` with a bed (`park_3_7`); soil and shade go bed by bed, while seeds on the ground and insects are shared. A wild seed that blew in is a find of the park's in `dbo.wild_find`. A park is caught up in parts of two weeks, each in its own transaction. Whoever takes a seed gets it as a row in `dbo.seed_gift` with the park as the giver (`GiftStore.TakeFromParkAsync`). `ParkWatch` begins parks and looks after them once an hour. Which annuals are at home in a zone follows from the zone's number and its neighbours' (`WildPopulations.FindZone`), and isn't stored.

**What the park gives back (ADR 0051).** Everything that others read from a park is settled first and never changes afterwards, so that a garden and the wild come out the same whoever looks first. The park's children of a week are rows in `dbo.wild_child`, settled when the week begins (`PlantStore.SettleWeekAsync`, `dbo.park_week`); `WildFlora` puts them in the place of other wild plants, and a find, a pod or a wild plant then has a kind or a cross. Gardens get the park's pollen from what was in flower there at noon of the day before, by the park's own saved events (`PlantStore.Insects.cs`). Before a garden is locked, the park of its region is caught up in transactions of its own (`ReadyParksOfAsync`), so no transaction holds a garden and a park. `ParkLife` keeps where somebody is today (`dbo.park_stay`, deleted after the day), who cared for a zone's parks in a week (`dbo.park_care`, deleted after a year) and dry spells, and writes the journal from them and the plants' events.

**Names in the parks (ADR 0053).** A zone knows each cross of its parks by one row in `dbo.zone_cross`, which holds its finder and its name. Every row of it in `dbo.bred_cross`, a park's or a gardener's, copies the name, so that everything else reads names as before. `ZoneCrosses` is the only writer: it enters new crosses after a park is looked after, and when a name changes it copies it in the same transaction. For that it locks the gardens and parks of the zone by their number, the order in which giving seeds locks them too.

**The wild (Phase 4, ADR 0046).** `WildPopulations` in the plant core reads `wild/wild-populations.v*.json`: for each kind how common it is, what it does in each season, what it can carry and which forms are uncommon. `WildFlora` draws a week's plants from it with the region's number and the Monday as the only seed, so nothing is stored and everybody sees the same. `PlantLife.ShowGrown` gives the looks of a grown plant that nobody lives through hour by hour. `FindStore` serves them and keeps what a gardener takes in `dbo.wild_find`: the seed's genes, its kind, and where and when it was found. A plant that was sown from a find points to it (`plant.wild_find_id`), and takes its kind from there, since its genome is no founder's. **Sightings** are drawn the same way: `Sightings` reads the four of `wild/sightings.json` and says on which Monday of a season each begins in a region, and `SightingStore` shows the one that is on and keeps what a gardener notes of it in `dbo.sighting_note`. `SightingWatch` looks once an hour and writes the notice. To change what grows wild, add a new version that counts from a Monday; one that has counted is never edited. From version 3 on a bird brings one seed a week from a region of another zone in the two seasons of migration (`WildFlora.FindOrigin`, `birds` in the file; ADR 0052). It is worked out from the week and the region like everything else there, so nothing waits for another region. Only a find and a gift keep where it came from (`brought_from`).

## Proposed solution layout (Assumption)

```
src/
  VirtualArboretum.Plant.Core/            domain: genome, life cycle, clocks, care
  VirtualArboretum.Environment.Fixed/     Phase 1 adapter, and the greenhouse
  VirtualArboretum.Environment.World/     outdoors: sun, climate and weather of a hexagon (ADR 0030)
  VirtualArboretum.Persistence.SqlServer/ plants kept in SQL Server (ADR 0022)
  VirtualArboretum.Api/                   ASP.NET Core host
  VirtualArboretum.Migrations/            DbUp migration runner (ADR 0006)
  VirtualArboretum.Tools.Regions/         dev console: chooses a region's parks and writes its file (ADR 0046)
  VirtualArboretum.Tools.Simulate/        dev console: runs a plant's life as CSV for tuning (ADR 0017)
tests/
  VirtualArboretum.Plant.Core.Tests/
  VirtualArboretum.Environment.Fixed.Tests/
  VirtualArboretum.Environment.World.Tests/
  VirtualArboretum.Persistence.SqlServer.Tests/  against a real SQL Server, or skipped
  Shared/                                 contract tests for adapters, and the test database, linked into the test projects that need them
  VirtualArboretum.Api.Tests/
wild/                                     what grows wild, in numbered versions, which travel with the API (ADR 0046)
regions/                                  the open regions and their parks, which travel with the API (ADR 0046)
contract/                                 what the front-end and back-end teams promise each other (ADR 0038)
db/migrations/
web/
  src/drawing/                            the plant as SVG
  preview/                                every state of the drawing, for development
```

## Cross-cutting concerns

- **Time:** inject `TimeProvider` (.NET 8+) everywhere. Never read the system clock in the core.
- **Randomness:** seeded random source injected into the core, so genetics and mutation can be replayed. It is a counter-based hash keyed by plant seed, step index and a named purpose, written in the core, not `System.Random` (ADR 0017).
- **Observability:** structured logging (`ILogger`) to file or console; no hosted APM. **(Assumption)**
- **Security:** Phase 1 needs at most one gardener identity. Location verification is a Phase 2+ concern.

## Decision records

Contested choices go in `docs/adr/NNNN-title.md`, each with context, options (for/against table), decision and consequences. See `docs/adr/0000-template.md`.
