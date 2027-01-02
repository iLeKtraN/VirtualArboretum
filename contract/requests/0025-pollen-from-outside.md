# 0025. Pollen from a wild plant

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

Insects now also bring pollen from the region's wild plants (`docs/spec/phase-4.md`, M30 to M35; ADR 0049). About one insects' pod in ten has such a parent. It is no plant in the garden, so the page can't show or open it. Until the gardener identifies the cross, it is a riddle where the pollen came from.

## What there is now

The types are in `api.ts`, the answers in `samples/outside.ts`.

- **`outside`** on a pod, in `origin` (drawer and journal) and in `parents` of a family is not `null` if the pollen came from outside. The pollen parent is `null` then. Its `kind` and `region` are `null` until the cross is identified. Afterwards they say, for example, Summer ember and Seattle.
- **No cross, no riddle.** If the wild parent is of the same kind as the plant, both are there from the start.
- **In a journal** a `pollinated` event has `side: "outside"`. Once it is known, it also has `other`, the name of the kind, and `region`.
- **Identifying can now be refused.** `POST /api/garden/{id}/identify` answers 200 with `isKindUnknown: true` if the gardener has never met the other parent's kind. Nothing is identified then, and they can try again later.
- **A kind is met** once the gardener has grown it, found its seed in the wild, or looked closely at such a plant. The first two the back end knows. For the third there is **`POST /api/kinds/seen`** with `kinds`, a list of up to 100 codes, which answers 204, also for kinds met before.
- **On the label of a gift** the pollen parent has `isWild: true`. Then only its `kind` is told, and nothing of the region.

## What is needed

1. **Must: "The pollen came from outside"** wherever a second parent is named: on a pod, in the drawer, in the journal and in the family. Once it is known: "from a wild Summer ember, near Seattle". Without this the page may say that the other parent isn't known, and the gardener looks for it among their own plants.
2. **Must: send `POST /api/kinds/seen`** when the gardener opens one plant, on the map of the wild or in a garden they visit. Not for every plant in sight. **Without it some crosses can't be identified.**
3. **Must: words for the refusal**, such as "Its other parent is a kind you haven't met yet."
4. **Should: "a wild Summer ember"** on the label of a gift with `isWild`.

Not to show: that a wild parent was of an uncommon sort. Nothing in the answers tells it.

## Answer

Agreed by the front end, 2027-01-01. We will distinguish outside pollen on pods, in the drawer, journal and family, showing the wild kind and region only when disclosed. We will explain an unknown-kind refusal, label wild gift parents and omit rarity. We will record kinds only on individual inspection in the wild or on a visit. No API change requested.
