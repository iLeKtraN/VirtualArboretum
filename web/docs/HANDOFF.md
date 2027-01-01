# VirtualArboretum front-end handoff

**FE.5b accepted · FE.5c verification ready for review**

Updated 2026-12-31. Start from the latest `main`. Read [AGENTS](../../AGENTS.md), [Current](CURRENT.md) and the [contract](../../contract/README.md). Check the [project handoff](../../docs/HANDOFF.md), [spec](../../docs/SPEC.md), [architecture](../../docs/ARCHITECTURE.md) and [contract changes](../../contract/CHANGES.md) before implementation. Keep status here and in Current, and procedures in [Working on the page](WORKING-ON-THE-PAGE.md).

1. Check worktrees and status and refresh main. PR #75 integrated FE.4b including #69. PR #74 added Goldenbough and #77 supplied the packet ranges.
2. [0012](../../contract/requests/0012-a-range-of-heights.md) uses the supplied ranges in packet text, image labels and Journal help. Keep the picture height. PR #81 retired the old guess-help height. PRs #80–82 supplied [0013](../../contract/requests/0013-representative-plant-templates.md) and the three scenery templates.
3. Keep `arboretum-j3e` on `ui-trial/j3e` at v1.49 with its local addendum. The [agreed language](../../contract/plant-language.md) governs generation. The [sky request](../../contract/requests/0007-draw-the-sky.md) was agreed in PR #76. FE.5 on `frontend/fe5-sky` uses the garden environment, H3 centre and SunCalc 2.1.4. Run `npm ci` after switching from FE.4b. Review [FE.5c results](CURRENT.md#fe5c-environment-verification) before FE.6 spatial integration. Use the [shared weather](../src/environment/weather.ts) and keep 2D projection adjustments separate. Keep the directional filter on the plant group so the soil joins across places.
