# 0023. Giving seeds, and letting one go

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

A gardener can give seeds from the drawer to somebody else, in any region (`docs/spec/phase-4.md`, M23 to M27; ADR 0048). A gift brings a label that says who gave it, how its parents looked and what its cross is called. And a seed that nobody wants can be let go (M29b), which works without anybody else too.

## What there is now

The types are in `api.ts`, the answers in `samples/gifts.ts`.

- **`GET` and `PUT /api/gifts/taking`**, `{ isOn }`: "Others can give me seeds". `null` until chosen, which counts as no. Switching it on needs a name (409).
- **`GET /api/gifts/people`**: who can be given seeds, by name. Who doesn't take any isn't in it.
- **`POST /api/gifts`** with `{ to, requestId, count }` and one of `pod`, `seed` (a code from the shelf), `find` and `gift` (to give on). `count` is 1 to 3, and 1 if left out. 204 once they are in the other drawer. 409 if there aren't so many in the drawer or the giver has no name, 404 if that person takes none. Send the same `requestId` again after a lost answer: it gives once.
- **`GET /api/gifts`**: the gifts in the drawer, each with its label and how many seeds are left. `POST /api/garden` with `gift` sows one.
- **`POST /api/seeds/let-go`** with one of the same four and `keep`, how many stay (0 if left out). Sent again it lets no more go.
- **The label** (`Gift`): `from` gave it and `by` bred or found it, which can be two people. `seedParent` and `pollenParent` have `looks` in flower to draw, or `null` if they hadn't flowered. They can't be opened. `isPollenUnknown` is for the pollen of an insect. A find has `found` in their place, and a seed of a season has neither. It never changes, but for the names of somebody who has left: then they are `null`.
- **A plant from a gift** has `isGift`, and its label is `gift` in its journal and in its family. The tree ends there, at the label's two parents.
- **Names:** `isGiven` on a cross or variety means that it keeps its name (409 on renaming), and `namedBy` says who named it, or `null`. In a visit, `crossNamedBy` and `varietyNamedBy` say so if that wasn't the owner. That a plant was a gift isn't told to visitors.
- **`given`** on a pod: which of its kept seeds were given away.
- **The notice `seed_given`**, in the new category `gifts`: in the list, and on a device only if that is turned on.

## What is needed

1. **Must: give a seed** from the drawer: choose who, and how many if there are several of the same. Show the label before it is given, and ask once more, since it can't be taken back. A find's label tells in which park it was found, which usually also tells in which region the giver lives.
2. **Must: gifts in the drawer**, with their label, to sow, give on or let go. And the label in the journal of a plant from a gift.
3. **Must: the switch**, in the settings, and asked once while `isOn` is `null`. Otherwise nobody finds it.
4. **Must: let a seed go**, after a question that says that it is gone for good.
5. **Must: no renaming** where `isGiven` is true. Show "named by" and the name.
6. **Should: the two parents of the label** at the top of the family tree of a plant from a gift.
7. **Should: say on the pod** that seeds of it were given away.
8. **Should: "named by"** when visiting.
9. **Should: words** for the category `gifts` in the notice settings.

Not to show: a count of gifts, given or received.

## Answer

Agreed by the front end, 2027-01-01. We will offer the receiving choice once when unset and keep it in settings. The drawer will support sowing gifts, giving or forwarding one to three seeds and letting seeds go. We will preview the label, explain the park and region disclosure, confirm irreversible choices and reuse the same request ID after a lost response. We will refresh on changed stock or eligibility.

We will preserve giver and breeder attribution with missing-name fallbacks, show the journal label and end the family tree at its two parents. We will respect locked names, credit naming on visits, indicate given seeds on pods and support opt-in gift notices without gift totals. No API change requested.
