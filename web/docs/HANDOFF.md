# Visual experiments · Handoff

Updated 2026-12-27 · Documentation v1.0 · Current study **F — Living Botany** · Last rendering commit `3c46a5b`

**Start here.** E is the approved painterly reference. F adds individual plant architecture and an open greenhouse. F is a local evaluation branch awaiting review. It uses sample plants and does not perform care, change the simulation or save a garden.

| Purpose | Working document |
| --- | --- |
| Scope and session routine | [Agent instructions](AGENTS.md) |
| Expected behaviour and evaluation | [Specification](SPEC.md) |
| Composition, motion and interface | [Design language](DESIGN-LANGUAGE.md) |
| Source map and rendering flow | [Architecture](ARCHITECTURE.md) |
| Rationale and alternatives | [Decisions](DECISIONS.md) |
| Limitations and checks needed | [Known gaps](KNOWN-GAPS.md) |
| Future sequencing | [Roadmap](ROADMAP.md) |
| Main-team proposals | [Integration](INTEGRATION.md) |
| History and recovery points | [Changelog](CHANGELOG.md) |

## Where the work lives

Local umbrella on Colin's machine is `D:\Projects\Programming\VirtualArboretum-FrontEndEval`. Run Git inside a checkout.

| Folder | Branch or reference | Purpose |
| --- | --- | --- |
| `main` | `main` | Main-team work. The trial's common ancestor is `2a0560a`. Check upstream before relying on its state. |
| `arboretum-e` | `ui-trial/e` and tag `ui-trial/baseline-e` at `15f3a3a` | Published visual reference. Preserve for comparison. |
| `arboretum-f` | `ui-trial/f` | Active local checkout, including these documents. No upstream configured at this handoff. |

A–D worktrees were retired. B survives at `ui-trial/archive-b`. C and D are ancestors of E. See [history](CHANGELOG.md). Nothing from the experiments has been merged into main as part of this work.

## Run the previews

From `arboretum-f/web` in PowerShell with Node 22 or later, use `npm ci` on a fresh checkout. If the server is already available use the links directly. Otherwise start it in a terminal with the following commands.

```powershell
$env:ARBORETUM_API = 'http://127.0.0.1:5100'
npm run dev -- --host 127.0.0.1 --port 5187 --strictPort
```

The proxy setting keeps the development default away from the real garden. No API or database is required for these pages. Use the explicit preview paths. The site root is the regular application. To compare E, run the same commands in `arboretum-e/web` with port 5186.

| Open | What to inspect |
| --- | --- |
| [F · Shoots](http://127.0.0.1:5187/preview/botany/?stage=2) | Pause the breeze. Compare three silhouettes before flowers appear. Swipe on a phone. |
| [F · Bloom](http://127.0.0.1:5187/preview/botany/) | Choose Paired, open a name, change stage, use Find at the pond and return. |
| [F · Pond](http://127.0.0.1:5187/preview/landscape/) | Open Collection and select a maple or briar. Compare Habit, Branches and Journal. Try rain, reversed wind and Tree shelter. |
| [F · Greenhouse](http://127.0.0.1:5187/preview/landscape/?area=greenhouse) | Compare both beds and four pots. Check the sides by panning. Switch to dusk, heavy rain and night. |
| [E · Approved reference](http://127.0.0.1:5186/preview/landscape/) | Compare the outdoor composition and older greenhouse. |

## Verification

From the active checkout's `web/` directory, run each command separately. The explicit Vite inputs cover both study entries. The normal `npm run build` targets API `wwwroot` outside the allowed folder and does not build these previews.

```powershell
npm run typecheck
npm test
node --input-type=module -e "import {build} from 'vite';await build({configFile:false,build:{outDir:'node_modules/.cache/study-only',emptyOutDir:false,rolldownOptions:{input:['preview/landscape/index.html','preview/botany/index.html']}}})"
```

From the **checkout root**, inspect scope and status. The last command should print nothing for F's committed changes since E.

```powershell
git status -sb
git diff --check
git diff --cached --check
git diff --name-only ui-trial/baseline-e...HEAD -- . ':!web'
```

At `3c46a5b`, type checking, all 196 tests across ten files and the two-entry build passed. Browser checks across F revisions included all 21 annual/stage combinations, reduced motion, pause/resume, returning from the pond, all 16 greenhouse entries, pot selection, branch inspection, weather and narrow/wide Edge layouts. The full annual matrix preceded the later shape refinements. These checks do not establish Android performance, WCAG conformance or production API compatibility.

## Resume here

1. Review F with Colin, especially the new woody forms, pre-flowering recognition, visibility of the rear bed and narrow-screen navigation. Capture decisions in [Decisions](DECISIONS.md).
2. Keep any agreed F refinements in the F worktree. No new experiment or promotion has been approved through this handoff.
3. The proposed next study is G, testing stable placement as gardens change. Start with [the roadmap](ROADMAP.md) and [placement questions](INTEGRATION.md#placement-and-identity). No main-team change is required to run F.
