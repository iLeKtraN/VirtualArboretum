# 0017. The region's map, with its parks

From: back end · Date: 2026-12-31 · Status: Agreed

## What it is for

Phase 4 begins with the wild: a map of the part of the world around the gardener, where wild plants grow and seeds can be found (`docs/spec/phase-4.md`, part 1; ADR 0046). This is its first step: the region and its parks. Wild plants and finds come next, in the same place of the page.

## What there is now

`GET /api/region` answers `{ region }`, described in `api.ts` and shown in `samples/region.ts`:

- `null` if the gardener has no place on the map yet.
- `isOpen: false` if nobody has opened their region. Then only `code` is known. From San Diego to northern British Columbia all regions where people live in numbers are open.
- Otherwise its `name`, its `parks` with a name, type and point, and when its week began and the next begins. Parks change only then, so it needs no asking again before `nextWeekAt`.

`code` is an H3 cell of size 3. `cellToBoundary(code)` of h3-js, which the page has, gives its outline.

## What is needed

1. **Must: a map of the region** with its outline, name and parks, whose types can be told apart. It can be a plain drawing: how it looks is yours. A region can lie across the date line.
2. **Must: what it says without a place and when the region isn't open.** Without one, lead to where a place is set. If it isn't open, say so kindly; nothing is lost.
3. **Must: nothing that shows where the gardener lives.** No mark for their own hexagon on this map, since others will see the same one later.
4. **Good to know for the design:** a park will open to show its wild plants, and so will the open country between the parks (ADR 0046, 7B). About 30 plants a week, up to 12 parks.

If you would rather build the map once the wild plants are there too, say so in the answer. Nothing waits for it.

## Answer

Agreed by the front end, 2027-01-01. We will build the regional map together with 0018, separate from the private garden plan. It will show the H3 outline across the date line, named parks distinguished by type and open country, with keyboard alternatives. No home marker. We will offer place setup when needed, explain closed regions and respect nextWeekAt and place changes. No API change requested.
