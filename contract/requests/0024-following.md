# 0024. Following a garden, and showing a flower to whoever gave its seed

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

A gardener can follow an open garden and hears of its first flowers and newly named varieties (`docs/spec/phase-4.md`, M28). And when a plant from a gift flowers, its owner can show it to whoever gave the seed, with one tap (M29a; ADR 0048). It builds on visits (request 0021) and gifts (0023).

## What there is now

The types are in `api.ts`, the answers in `samples/following.ts`.

- **`PUT` and `DELETE /api/gardens/{id}/follow`** answer 204, also if nothing changes. Following a garden that isn't open answers 404. `GET /api/gardens` says `isFollowed` of each.
- **The owner is told once**, with the notice `garden_followed` in the category `visits`. When the garden is closed, nobody follows it any more, and who wants to has to do so again once it is open.
- **The news** are the notice `garden_news`, in the new category `news`, at most once a day for each garden. A first flower is told only after its owner has had it on the screen, which the page says with `POST /api/garden/seen` (request 0021). **Without that no flower is ever news.**
- **`canShowTo`** on a plant in the garden and in a journal is the giver's name while there is a flower to show, and `null` before, afterwards and for every other plant.
- **`POST /api/plants/{id}/show`** shows it: 204, also if it was shown before. 409 if there is nothing to show or nobody to show it to.
- **The giver's notice** is `flower_shown`, in the category `gifts`. It has `flower`, with an `id` for the picture's shape and `looks` to draw. The plant can't be opened with it. For every other notice `flower` is `null`.

## What is needed

1. **Must: follow and stop following** on a garden that one visits, and in the list of open gardens.
2. **Must: "Show it to" and the name**, on a plant with `canShowTo`. One tap and no question; afterwards it is gone. Don't ask for it in any other way, and don't tell it as something to be done.
3. **Must: draw the flower** in the notice, by daylight.
4. **Should: words** for the category `news` in the notice settings.

Not to show: how many follow a garden, not even to its owner.

## Answer

Agreed by the front end, 2027-01-01. We will support following and unfollowing in the list and on visits, handle a garden closing, and offer news in notice settings without follower counts. First-flower news depends on acknowledging the visible garden under 0021.

Where canShowTo names a giver we will offer a single optional tap on the plant and in its journal. We will remove the action after sharing and refresh on conflict. The notice will show the supplied flower by daylight using its own picture identity, without opening the plant. No API change requested.
