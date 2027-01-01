# 0014. Show the soil outdoors

From: back end · Date: 2026-12-31 · Status: Agreed

## What it is for

Where a plant stands outdoors now matters (ADR 0044). Taller plants in leaf shade the places beside, before and behind them, fallen leaves cover the ground, neighbours share water, and the soil feeds the plants. A gardener should be able to see why one place needs water twice a week and another hardly ever, and how an empty place is before they sow there.

## What is needed

`GET /api/garden` has `soil`: one entry for each of the eight places outdoors, in order, also for empty ones. It is an empty list without a place on the map. All values but `number` are shares from 0 to 1, rounded to three places, and never `null`.

| Field | Meaning |
| --- | --- |
| `number` | The place, 1 to 4 in the back row from the left, 5 to 8 in front |
| `moisture` | With a living plant there, its own water. Otherwise how moist the empty place is now |
| `food` | How much food the soil holds, of the most it can. A new garden starts at about 0.17, and that is no sign of neglect |
| `leafCover` | How much of the ground fallen leaves cover |
| `slowerDrying` | By how much shade, leaves and the plant's own roots slow drying today, together. 0.5 means that water lasts twice as long |

1. **Must:** an empty place outdoors tells how moist it is, in words as well.
2. **Nice:** fallen leaves and dark or pale earth in the drawing, and `slowerDrying` in words near a plant's water, such as "Dries half as fast here".

Shade, leaves and food change once a day, at midnight by the sun at the gardener's place. Only `moisture` changes by the hour.

`soil` is optional in `api.ts` so that your tests still pass. It is always sent, so please make it a must when you use it. `samples/garden.ts` has it, with a small shrub that begins to shade its neighbours. Seeds on the ground, seedlings and a switch for each place come later, in a request of their own.

## Answer

Agreed by the front end, 2027-01-01. FE.6a will show empty outdoor moisture in words and visually in the garden, including the accessible view. We will require soil in the page type, join by place number and accept an empty list without a map place.

We will use the supplied moisture, leaf cover and slower drying observations. Rendered shadows have no biological effect. Food near 0.17 is ordinary for new soil. Seeds, seedlings and switches await their own request. No API change needed.
