# VirtualArboretum front-end handoff

**FE.4b accepted · Request 0012 implemented**

Updated 2026-12-31. Start from the latest `main`. Read [AGENTS](../../AGENTS.md), [Current](CURRENT.md) and the [contract](../../contract/README.md). Check the [project handoff](../../docs/HANDOFF.md), [spec](../../docs/SPEC.md), [architecture](../../docs/ARCHITECTURE.md) and [contract changes](../../contract/CHANGES.md) before implementation. Keep status here and in Current, and procedures in [Working on the page](WORKING-ON-THE-PAGE.md).

1. Check worktrees and status and refresh main. PR #75 integrated FE.4b including #69. PR #74 added Goldenbough and #77 supplied the packet ranges.
2. [0012](../../contract/requests/0012-a-range-of-heights.md) uses the supplied ranges in packet text, image labels and Journal help. Keep the picture height. The back end can retire the old guess-help height once this reaches main.
3. Keep `arboretum-j3e` on `ui-trial/j3e` at v1.49 with its local addendum. The [agreed language](../../contract/plant-language.md) governs generation. The [sky request](../../contract/requests/0007-draw-the-sky.md) was agreed in PR #76. Implementation is pending.
