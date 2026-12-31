# Changes to the contract

Newest first. **Goes** means that a field is still sent, but will be removed once the page no longer reads it.

| Date | Change |
| --- | --- |
| 2026-12-31 | **New:** `environment` in `GET /api/garden`: the server's time, the hexagon, the moon, day or night in the greenhouse and outdoors, and the weather at the gardener's place, with or without a plant there. `plants[].weather` stays |
| 2026-12-31 | The contract starts here, with the API as it is on `main`. `api.ts` now also describes `parents.isPollenUnknown` in a family, which was already sent |
