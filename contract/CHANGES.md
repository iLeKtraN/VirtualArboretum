# Changes to the contract

Newest first. **Goes** means that a field is still sent, but will be removed once the page no longer reads it.

| Date | Change |
| --- | --- |
| 2026-12-31 | **New:** `pods` in a replay, with the `flowering`, `pollinatedAt` and `flower` of every pod the plant bore, for past plants too, and `flowering` in each of its `moments`. **New sample:** `replay-pods.ts`. Asked for in the answer to request 0006 |
| 2026-12-31 | **New:** `environment.outdoors.sky`, the clouds, wind, gusts, humidity and visibility in this hour, only for the eye, and `environment.outdoors.timeZone`, for a clock. Both can be `null`, and so can each value in `sky`. Request 0007 says more |
| 2026-12-31 | **New:** `openFlowers.forPollen`, the flowers that can get pollen now, and `pods[].flower`, the flower that a pod grows on, or `null` for one from before. `POST …/pollen` takes `flower` and `flowering`. **Changed:** a flower bears one pod, so pollen can be refused with 409 because all open flowers bear one; a cut leaves flowers with a pod. Request 0006 says more |
| 2026-12-31 | **New:** `dna` for every plant in the garden: its genes that show and how far it has grown, in the plant language, version 1. Request 0005 says more. **New sample:** `plant.ts`. **Changed:** the flowers of a bred plant that flowers again and again aren't held back any more between two flowerings, once it has had buds |
| 2026-12-31 | No field changed. Winterwake is written in the genes of the plant language, so some of its numbers in the samples differ a little (height, leaves and stems of a young one). The genes themselves aren't sent yet. Two genes that the page never gets, `FDE` and `WKE`, are added to the language; its version stays 1, because nothing that is sent or drawn changes |
| 2026-12-31 | **New:** `iridescence`, `moonBloom`, `sapHue`, `followsSun`, `podSound` and `stemHabit` in `looks.plant` and `looks.branch.part`, for the eight looks that only bred plants can have. Request 0002 asks to draw them. **Changed:** `openFlowers` is `false` for a plant in flower while its flowers wait for the full moon |
| 2026-12-31 | **New:** `looks.flowers.pruned`, the heads cut in this flowering. **Changed:** `buds`, `opened`, `spent` and `pods` no longer count those heads; before, they counted as open again. While the plant flowers, new heads grow in their place and raise `buds` and `opened`. Request 0001 says what to do with it |
| 2026-12-31 | **Changed:** `heightCm`, `leafPairs` and `sideShoots` no longer fall because of poor care. They fall only when the plant is dying or healthy growth is cut (ADR 0040) |
| 2026-12-31 | **New:** `environment` in `GET /api/garden`: the server's time, the hexagon, the moon, day or night in the greenhouse and outdoors, and the weather at the gardener's place, with or without a plant there. `plants[].weather` stays |
| 2026-12-31 | The contract starts here, with the API as it is on `main`. `api.ts` now also describes `parents.isPollenUnknown` in a family, which was already sent |
