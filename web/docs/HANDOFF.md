# VirtualArboretum front-end handoff

**FE.3 engine accepted · FE.3a drawing and performance ready for review**

Updated 2026-12-31. Start in `arboretum-fe3` on `frontend/fe3-dna`. Read [AGENTS](../../AGENTS.md), [Current](CURRENT.md) and the [contract](../../contract/README.md). Check the [project handoff](../../docs/HANDOFF.md), [spec](../../docs/SPEC.md), [architecture](../../docs/ARCHITECTURE.md) and [contract changes](../../contract/CHANGES.md) before implementation. Keep status here and in Current, and procedures in [Working on the page](WORKING-ON-THE-PAGE.md).

1. Check worktrees and status, refresh main and check [PR #69](https://github.com/iLeKtraN/VirtualArboretum/pull/69). It was open at FE.3 implementation. This branch starts at main `4edb3f5` and merges the accepted FE.2 head `d1f106e` locally at `3880f18`. Before submitting FE.3, check the diff against merged FE.2 or use its branch as the review base while it remains open.
2. Review FE.3a in the [preview](http://127.0.0.1:5221/preview/). Compare DNA · Winterwake 60% and 70% and DNA · Broad tree. Colin accepted the [0005](../../contract/requests/0005-draw-from-dna.md) engine. All 19 examples still pass. See Current for timings and remaining checks. Keep `arboretum-j3e` on `ui-trial/j3e` at v1.49 with its local addendum. The [agreed language](../../contract/plant-language.md) governs generation.
3. FE.4 covers [individual flower selection](../../contract/requests/0006-tap-one-flower.md). The [sky request](../../contract/requests/0007-draw-the-sky.md) still needs an answer. Use samples or the scratch garden for testing. Port 5000 may be the living garden.
