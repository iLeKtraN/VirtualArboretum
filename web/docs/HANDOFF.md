# VirtualArboretum front-end handoff

**Next milestone · FE.3 · Deterministic plants from DNA**

Updated 2026-12-31 after Colin accepted FE.2.

## Start here

Read [repository instructions](../../AGENTS.md), [current front-end state](CURRENT.md) and the [team contract](../../contract/README.md). The [project handoff](../../docs/HANDOFF.md) covers the back end. Check the relevant [specification](../../docs/SPEC.md), [architecture](../../docs/ARCHITECTURE.md) and [contract changes](../../contract/CHANGES.md) before implementation. Keep front-end status here and in Current. Put test procedures in [Working on the page](WORKING-ON-THE-PAGE.md).

1. Inspect `git worktree list` and `git status -sb`, fetch `origin/main` and check [PR #69](https://github.com/iLeKtraN/VirtualArboretum/pull/69). FE.2 was submitted on `frontend/fe2-bred-traits` in `arboretum-fe1`. If the PR is still open, read these notes on that branch and keep the review branch separate. Start FE.3 on a short branch from current main. Account for FE.2 before integrating with the renderer.
2. Preserve the `arboretum-j3e` worktree on `ui-trial/j3e` as a graphical reference. Its visual baseline is v1.49. Leave its local addendum in place. The agreed [plant language v1](../../contract/plant-language.md) supersedes the trial's genetic hypotheses.
3. Begin with [request 0005](../../contract/requests/0005-draw-from-dna.md). Build a deterministic TypeScript geometry model in `web/` independently of SVG, camera position and drawing detail. Compare it with the shared examples before connecting garden and plant views. [Current](CURRENT.md) lists the acceptance checks and integration points.

## First verification

From `web/`, use `npm ci` in a fresh worktree. Run `npm test` and `npm run build -- --outDir node_modules/.cache/fe3-build`. That build includes both TypeScript checks and keeps generated files out of the API tree.

Use `/preview/` for visual checks. The previous server used port 5219 in the FE.2 worktree. Start a separate server in PowerShell from the new worktree's `web/` directory.

```powershell
$env:ARBORETUM_API = 'http://127.0.0.1:5100'
npm run dev -- --host 127.0.0.1 --port 5220 --strictPort
```

Open `http://127.0.0.1:5220/preview/`. Samples work without a running API. The user's development API at `localhost:5000` may connect to the living garden. Use fixtures or the [scratch garden](WORKING-ON-THE-PAGE.md#scratch-database-and-api) for tests that change state.
