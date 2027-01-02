# 0026. The living park

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

Each region with a gardener has a garden that nobody owns: "Seattle's living park" (`docs/spec/phase-4.md`, M37 to M39; ADR 0050). Its plants grow, seed themselves and die as at home. Who lives in the region can water it and take seed there. Everybody else can look.

## What there is now

The types are in `api.ts`, the answers in `samples/park.ts`.

- **`GET /api/park`** is the park of one's own region, as `park`. It is `null` without a place, or while the region isn't open. It is 424 if the park can't begin yet, because a service doesn't answer. Try again later then.
- **Four beds of eight places.** Each bed is laid out like a garden outdoors, so places 1 to 4 are its back row. A plant says its `bed` and `number`. The stream runs through the beds with `hasStream`.
- **A bed is `moist`, `drying` or `dry`.** **`POST /api/park/beds/{number}/water`** with `{ requestId }` waters one unless it is moist (409). It answers with the park as it is then.
- **A ripe pod has `seedsToTake`.** **`POST /api/park/pods/{id}/take`** with `{ requestId }` takes one. One of each pod always stays. It counts among the three finds of the week, as `findsLeft` says, and `GET /api/region/wild` counts it too. It answers with the park.
- **The seed is in `GET /api/gifts`**, with a label like that of a gift. Its `livingPark` is the region's name. `from` is `null` for whoever took it, and so is `by`. When it is given on, `from` is the giver. It is sown, given and let go like any gift.
- **`GET /api/parks`** lists all parks, and **`GET /api/parks/{region}`** shows one. In another region's park `findsLeft` is `null` and nothing can be taken.
- **The notice `park_dry`**, in the list only, at most once in two weeks.
- **From 2027-01-11 each zone has its own wild plants.** Seven regions side by side make a zone, and four of the seven annuals are at home there. Nothing in the answers changes.

## What is needed

1. **Must: a page for the park**, drawn like a garden by the visitor's own hour (`isDaylight`). On a phone probably one bed at a time. Say by words that the stream waters two of the beds.
2. **Must: watering a bed**, offered only if it isn't moist.
3. **Must: taking seed** from a pod with `seedsToTake`, and how many finds are left.
4. **Must: a label with `livingPark`**: "from Seattle's living park". Without it the page would say that nobody knows where it came from, or that its giver has left.
5. **Should: the list of parks**, and a look at each.
6. **Should: send `POST /api/kinds/seen`** when somebody opens one plant there (request 0025).

Not to show: needs, meters or warnings of single plants there, or who watered. Nobody is to blame when a plant dies. An unidentified cross (`kind` is `null`) is called that. Identifying and naming come later.

## Answer

Agreed by the front end, 2027-01-01. We will draw four beds by visitor daylight, explain the stream and offer watering only for eligible local beds. Seed collection will respect seedsToTake and the shared weekly finds balance. We will handle unavailable parks and stale replies, label living park gifts, support read-only visits and record individual inspections under 0025. We will omit personal watering history, individual needs and warnings, and label unidentified crosses. No API change requested.
