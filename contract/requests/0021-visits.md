# 0021. Opening a garden and visiting others

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

A gardener can open their garden, and others who have joined can look at it (`docs/spec/phase-4.md`, M14 to M19; ADR 0047). A visit is for looking only. Colin can try it before anybody is invited: "as a visitor" needs nobody else. It builds on request 0020, because a visitor has to sign in by name.

## What there is now

The types are in `api.ts`, the answers in `samples/visit.ts`.

- **`GET` and `PUT /api/garden/open`** with `{ isOpen }`. A garden is closed until its owner opens it. 409 if the keeper has no name yet.
- **`GET /api/gardens`**: the open gardens of others, by name. A closed one isn't in it.
- **`GET /api/gardens/{id}`**: a visit. 404 if it isn't open, also if it was closed a moment ago. 503 with `Retry-After` if the garden is still catching up after the computer was off.
- **`GET /api/garden/as-visitor`**: one's own garden in the same form, open or not.
- **`POST /api/garden/seen`** with `{ worldTime }`: what the owner has had on the screen.
- A new notice, `garden_visited`, in the new category `visits`: "Ada visited your garden". Once a day for each visitor.

**A visitor sees the whole garden by their own time of day**, the greenhouse too: who comes after dark sees leaves glow. `isDaylight` says which it is, and every plant's `looks.isDaylight` is the same. The owner's hour, weather and place aren't sent. Draw the sky as in the visitor's own garden (their sun and moon, from their own `GET /api/garden`), but clear.

**What the owner hasn't seen yet is held back.** Flowers are then buds without colour or form (`flowerColour`, `petalForm`, `FLC`, `FLD` and `PTN` are `null`), and a hidden trait or a mutated branch isn't sent at all. Nothing says that something was held back, and the page shouldn't either.

## What is needed

1. **Must: send `seen`.** Whenever the garden with its plants is really on the screen: the tab is visible and the view of the garden is open, on opening and after each refresh while it stays so. Send the `environment.worldTime` of the answer that is shown, not the clock. A notice, a journal or a tab in the background doesn't count. **Until the page does this, visitors see every flower as a bud.** What shows only in the dark counts once it was seen while it was dark in the garden, which the server works out.
2. **Must: open and close one's garden**, with "See it as a visitor does" beside it. Say what others see (plants, names, kinds, soil) and what they don't (notes, guesses, care, place, weather).
3. **Must: the list of open gardens**, in the order sent, and the visit, drawn from `dna` and `looks` as in one's own garden. Nothing can be tapped to change anything. A plant shows its name and kind. `id` shapes the plant as at home.
4. **Must: tell visitors that the owner hears of the visit**, in a few words near the list.
5. **Must: no counts of visits, plants or gardens**, and no order but the one sent (M19).
6. **Should: read a visit again now and then**, no more than once a minute. That makes no second notice.
7. **Should:** a device gets the notice of a visit only if the owner turns that on, under the settings for notices. The category comes with the options there, so check that it reads well.

## Answer

Agreed by the front end, 2027-01-01. After 0020 we will acknowledge only the owner's visible garden on display and refresh using the displayed worldTime. We will explain sharing, support opening, closing and self-preview, and tell visitors that the owner hears about a visit.

Visits will be read-only, in server order without counts. We will draw the supplied plants by stable ID in the visitor's clear sky and light, respecting redactions. We will handle closure and catch-up, refresh at most once a minute and check opt-in device notices. No API change requested.
