# VirtualArboretum front-end handoff

**FE.5c accepted · Next milestone FE.6 — Spatial garden integration**

Updated 2026-12-31. Colin accepted FE.1 through FE.5c, including the stronger mobile wind response. FE.6 has not started. The intended primary garden is a walkable 3D outdoor space and greenhouse with plant inspection, using J3.E v1.49 as the graphical reference. Keep the 2D garden as an accessible fallback and retain the Journal, herbarium and packet illustrations.

## Start the next thread here

1. Start in the **`arboretum-fe3` worktree**. Read this file, [AGENTS](../../AGENTS.md), [Current](CURRENT.md) and [Working on the page](WORKING-ON-THE-PAGE.md#fe6-spatial-integration-checks). Use these three web documents for handoff, evidence and procedures.
2. Check `git worktree list`, status and refresh `origin/main`. Use the latest main containing [FE.5 PR #85](https://github.com/iLeKtraN/VirtualArboretum/pull/85). It includes the same-origin weather texture fix at `454053d`, [request 0007](../../contract/requests/0007-draw-the-sky.md) and PR #84’s soil fields. Start FE.6 on a fresh branch from that baseline.
3. Read the latest `docs/HANDOFF.md`, `docs/SPEC.md`, `docs/ARCHITECTURE.md`, `contract/README.md`, `contract/CHANGES.md` and open requests. Assess [request 0014](../../contract/requests/0014-show-the-soil.md) alongside the layout. No answer has been sent.
4. Preserve **`arboretum-j3e` on `ui-trial/j3e` at `0a60f86`**. Keep its untracked `web/docs/BACKEND-ADDENDUM-A.md` and local reference images intact. Read its `web/docs/HANDOFF.md`, `CURRENT.md`, `INTEGRATION.md` and `VERIFICATION.md` for the trial. Use the agreed [plant language v1](../../contract/plant-language.md) and current API for production behaviour. Trial growth rules and fixture actions are experiments.
5. **Present the proposed FE.6 architecture, first working slice and verification plan before coding.** Preserve the [same-origin asset checks](CURRENT.md#fe6-integration-notes). Keep implementation in `web/`. Follow the contract workflow for cross-team changes.

## Suggested first slice

Load a spatial view on demand from the existing garden. Start with a read-only view of the actual numbered places, including empty soil, one inspectable DNA plant, current sky and a working return to the 2D garden. Preserve page navigation, focus, identity on refresh and cleanup when leaving. Demonstrate both a fixture and the scratch API when available. Decide how to load Three.js, handle WebGL failure and map the camera and controls in the plan.

Then extend to all plants and greenhouse positions, scenery, weather in world space, care and exact flower selection. Compare with the preserved spatial reference throughout. This sequence is a recommendation for the new thread to assess.
