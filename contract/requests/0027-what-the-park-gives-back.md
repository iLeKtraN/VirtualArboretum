# 0027. What the living park gives back

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

A park that is cared for gives something back to its region (`docs/spec/phase-4.md`, ADR 0051). Its seeds come up in the wild, insects carry its pollen to the gardens nearby, and a journal tells what happened there. Seven regions side by side make a zone. Who lives in a zone can help in each of its parks, but in another region's park only on a day when they are there.

It builds on request 0026, which can come first. Nothing that the page shows today breaks without this one.

## What there is now

The types are in `api.ts`, the answers in `samples/park.ts` (`journal`, `there` and `child` are new).

- **A wild plant can be a cross.** In `GET /api/region/wild` and `GET /api/seeds/found`, `isCross` says so. Then `kind.name` is the cross's made-up name and `kind.latinName` is `null`. At most two of a week's plants are crosses. `isFromPark` says that the plant's seed came from the region's living park.
- **Pollen from outside can come from a park.** Once the cross is identified, `outside` has `name`, the kind or cross that it came from, and `isFromPark`. If that was a cross, `kind` is `null`. So use `name` rather than `kind.name`. In a journal's `pollinated`, `detail` has `from_park: true`. On a gift's label the pollen parent has `isFromPark`, without the region.
- **The parks of a zone begin together.** `GET /api/parks` has `isInZone` and `hereUntil`.
- **"I'm here": `PUT /api/here`** with `{ region }`, the number of the region that the device stands in, or `null` to take it back. It counts until midnight there, for one region at a time. It answers with the list of parks. 409 if that region isn't in the gardener's zone.
- **`POST /api/parks/{region}/beds/{number}/water`** with `{ requestId }` waters a bed of any park that says `canWater`, one's own too. Otherwise it is 409. It answers with the park.
- **`GET /api/parks/{region}/journal`**, newest first: the sowing, the first flower of each kind, a hidden trait seen for the first time, dry spells, and who cared for the zone's parks in a week. The line about care comes once its week is over. It doesn't say which park, how often or when.
- **Names in that line** are only of those who said yes, and only who lives in the zone gets them. Everybody else is counted in `others`. `showsName` on a park is the gardener's own answer, `null` until they have chosen. **`PUT /api/park/name`** with `{ shows }` sets it (204), for earlier lines too.

## What is needed

1. **Must: say where a wild plant's seed came from,** "its seed came from Seattle's living park", with `isFromPark`.
2. **Must: call a cross a cross** among wild plants and found seeds, with its name and without a Latin one. Don't say that it is uncommon.
3. **Must: `name` in place of `kind.name`** wherever pollen from outside is told, and "from Seattle's living park" with `isFromPark`. On a gift's label say "from a living park".
4. **Must: the journal** on the park's page. "Ada, Ben and somebody else looked after the zone's parks this week." If nobody is named, say how many. It has no line about deaths, and nobody is to blame for a dry spell.
5. **Must: ask about the name** once, where the journal is, while `showsName` is `null`: "Show your name in the journal of your zone's parks? Its gardeners will see that you live somewhere in the zone." If `regionsInZone` is 1, say "that you live in this region" instead. It can be changed there later.
6. **Should: "I'm here"** on another park of the zone (`isInZone`, not `isOwn`). The device finds its place and works out the region itself, **an H3 cell of resolution 3**, and sends only that number. Coordinates never leave the device, as for the garden's place. If the region is another than the park's, say so kindly. While `canWater` is true, offer watering as in the own park.

Not to show: who watered which park, how often, or a count to beat.

## Answer

Agreed by the front end, 2027-01-01. We will label wild crosses, park seed and pollen origins including gifts, and use the supplied outside name. We will show the park journal with aggregate care, ask for name consent with the appropriate regional disclosure and support changing it. Optional visits will use local H3 resolution 3, sending only the region, with withdrawal and expiry. Watering follows canWater. No API change requested.
