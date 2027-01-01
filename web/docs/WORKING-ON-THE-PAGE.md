# Working on the page

For the next milestone, see the [front-end handoff](HANDOFF.md) and [current state](CURRENT.md). This guide covers preview routes, the scratch environment and manual checks.

For the front-end team (ADR 0038). What the page's code relies on, what the server blocks, and how to try the page without the real arboretum. The team may change this file as it changes the page. It replaces `docs/UI-TRIAL-BRIEF.md` of 2026-12-26, whose limits on what may change no longer hold: everything in `web/` is the team's own. What the API sends is in `contract/README.md`.

## 1. What the code relies on

The page is plain TypeScript without a framework. Each view is built by functions that also handle its buttons, refreshing and keyboard focus, so the look and the behaviour share files. The FE.5c browser fixtures cover selected garden behaviours. Exercise buttons, navigation and focus manually as well.

**Keep these names.** The code looks them up or sets them. You can style them freely.

| Name | Used for |
| --- | --- |
| `#page`, and one `h1` in every view | Where views go; the keyboard's place and the tab's title |
| `.status` with `role="status"` | Short messages such as "Watered." |
| `.care`, `.standing`, `.pods`, `.identify`, and `header` in the plant view | Their buttons are turned off when the server can't be reached |
| `.fill`, `.line` | The code sets their `width` and `left` to show a meter |
| `.is-low`, `.is-over`, `.main-action`, `.problem`, `.is-moving`, `.is-free`, `.is-offer` | States that come and go |
| `data-night` on `<html>` | Night. Every colour needs a night value |
| `data-condition`, `data-is-problem`, `data-has-new`, `data-level` | States to style |
| `data-number`, `data-note`, `data-kind` | Where the keyboard's place returns to |
| `web/src/drawing/picture.css` and `picture.ts` | Plant movement, including the `fall` animation and local dry-pod responses |

**Keep these behaviours.**

- `[hidden] { display: none !important; }` stays. Without it, buttons that aren't on offer appear.
- An empty `.status` or `.problem` takes no room but must not be `display: none`, or screen readers miss the message.
- `.only-spoken` is text for screen readers: out of sight, never removed.
- Buttons that are off have `aria-disabled="true"`, not `disabled`. They need to look off.
- The page refreshes itself every minute. Keep each view's `close()` and what it stops.
- Outdoors has 8 places and the greenhouse 4, drawn so that neighbours share the ground. `.bed` has four columns for that reason.
- A replay and the garden's beds stay light at night on purpose: each has its own time of day.

**Keep it usable by everyone** (SPEC §7.7). The page meets WCAG 2.2 AA, and has to go on doing so:

- Text contrast of at least 4.5:1, or 3:1 for large text, by day and by night.
- Colour is never the only sign.
- Everything works from a keyboard, with a focus outline that can be seen.
- Buttons and links outside running text stay at least 2.75rem high.
- The `prefers-reduced-motion` and `forced-colors` rules stay, and cover any new movement.

## 2. What the server blocks

The API serves the built page with a strict security policy: everything must come from the page's own address. `npm run dev` **doesn't apply it**, so these seem to work there and then fail in the built page:

- Fonts, styles, scripts and pictures from other sites, such as Google Fonts.
- `data:` pictures, also inside CSS.
- `style="..."` attributes and `<style>` elements. Setting `element.style.width` from code is fine.

Don't change the policy. Check the built page as in §4.

## 3. A garden to try things in

**Never use the real arboretum.** It holds a living plant and its history, and care can't be undone. On Colin's PC the real API runs on port 5000 and the real database on port 1433. A trial has its own of both, on ports 5100 and 14333. Never use `--environment Development` for the trial: it reads stored settings that lead to the real database.

You need Git, Docker, the .NET SDK 10 or later, and Node 22 or later. The steps below were tried on Linux on 2026-12-26. They haven't been tried on Windows.

### Two folders

To compare a change with the page as it is, keep a second folder on `main`:

```
git worktree add ../arboretum-a origin/main
git worktree add -b ui/<topic> ../arboretum-b origin/main
```

Merge `main` into a branch that lives longer than a few days, because the contract and the API go on there.

### Scratch database and API

Run these in `arboretum-a`. The passwords are only for this throwaway database, which can't be reached from other computers.

```bash
docker run -d --name arboretum-ui-trial -p 127.0.0.1:14333:1433 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Scratch-Only-1' mcr.microsoft.com/mssql/server:2025-latest
export ConnectionStrings__VirtualArboretum='Server=127.0.0.1,14333;Database=ArboretumUiTrial;User ID=sa;Password=Scratch-Only-1;TrustServerCertificate=True'

# about 20 seconds later, when the database has started:
dotnet run --project src/VirtualArboretum.Migrations -- --database ArboretumUiTrial --create-database

dotnet run --project src/VirtualArboretum.Api -- hash-password     # type trial-password; it prints the hash
export Gardener__PasswordHash='<the hash>'

dotnet run --project src/VirtualArboretum.Api -- --environment Trial --urls http://127.0.0.1:5100
```

In PowerShell, write `$env:NAME = '...'` instead of `export NAME='...'`. The settings last as long as the window. If one is missing the API stops and says so.

Then, in another window, fill the garden:

```
node scripts/plant-trial-garden.mjs
```

It plants ten plants of every age: a seed, a seedling, some in flower or with ripe pods, one neglected and one dead. They go on living, so after a few days start again: stop the API, `docker rm -f arboretum-ui-trial`, and repeat the steps.

It sets the garden near Sydney, where it is summer. That asks `power.larc.nasa.gov` for the climate, and the API asks `api.open-meteo.com` for the weather. If the first is blocked, the script stops with a message.

### Both versions side by side

In `arboretum-a/web` and in `arboretum-b/web`, with `ARBORETUM_API` set to `http://127.0.0.1:5100` in both windows:

```
npm ci
npm run dev -- --host 127.0.0.1 --port 5181 --strictPort     # the page as it is; use 5182 for the other folder
```

Open http://127.0.0.1:5181 and http://127.0.0.1:5182 in Chrome or Edge. One sign-in counts for both.

- Write `127.0.0.1`, not `localhost`. Browsers share cookies between ports, so signing in to the trial on `localhost` signs that browser out of the real arboretum there.
- Without `ARBORETUM_API` the page asks port 5000, the real one. If you see a sign-in that refuses the trial password, stop and check that first.
- Both show the same plants: watering one in one version waters it in the other.

To see night at any time, run `document.documentElement.toggleAttribute('data-night')` in the browser's console. It lasts until the next refresh, at most a minute.

### Preview pruning without the API

FE.1 implements [request 0001](../../contract/requests/0001-pruned-heads.md). Run `npm run dev` in `web/` and open `/preview/`. Keep the same plant ID and let each picture settle before choosing the next sample.

| Samples in order | What to check |
| --- | --- |
| Spent flowers → After pruning → Replacement buds | Six heads fall, leaving six short stubs. Heads 6–9 stay in place. Bud 10 is full size and bud 11 is still growing. |
| Shrub with spent flowers → Shrub after pruning → Shrub replacement buds | Seven heads fall. Heads 7–21 stay in place. New buds extend beyond the regular tips. |

Select the first sample again to check that the stubs disappear. With reduced motion on, the same heads disappear immediately. The picture description counts cut stalks separately. In replay the counts change together at the recorded moment of a cut.

### FE.1a — pruning around pods

In `/preview/`, choose **Pods on 0 and 2 → After cutting 1 and 3 → Head 5 growing**. Repeat with the shrub samples. Only heads 1 and 3 should fall. The pods stay on 0 and 2, flower 4 stays in place and head 5 emerges at 40% growth. With reduced motion the same cuts happen immediately.

**API sample · pod on 8** uses [the service's example](../../contract/samples/plant.ts). Check for seven stubs, flower 7, a pod on 8 and emerging head 9. The aggregate pod count is still zero in this example.

The garden and plant view use the current flowering's assigned pods. Branch pods have their own numbering. Earlier and unassigned pods remain in the list. Replay and Journal pictures use the [replay assignments](../../contract/samples/replay-pods.ts) for each flowering from the recorded pollination time. Selecting a flower for pollen is separate work.

### FE.3 — plants from DNA

From `web/`, run `npm ci` in a fresh checkout, then `npm test` and `npm run build -- --outDir node_modules/.cache/fe3-build`. Use `npm test -- geometry.test.ts dnaDrawing.test.ts` for the [shared examples](../../contract/plant-language-examples.json) and live drawing checks. Leave the fixtures unchanged.

In PowerShell, set `$env:ARBORETUM_API='http://127.0.0.1:5100'` and run `npm run dev -- --host 127.0.0.1 --port 5221 --strictPort`. Open [the preview](http://127.0.0.1:5221/preview/). Selecting an API specimen restores its original plant ID.

- Compare **DNA · mutated branch** with **DNA · cut branch**. Look for a stub where the branch joined the first stem.
- Compare **DNA · first leaves** with **DNA · young Winterwake**. The first has seed leaves and a true pair. Winterwake has winter buds and no leaves.
- Check **DNA · Tall amber** and **API sample · pod on 8**. The latter has discovered bioluminescence but the observation shows no glow. Change the ID and restore it to check repeatability.

### FE.4 — one flower at a time

Run `npm test -- flowers.test.ts heads.test.ts` from `web/`. Use the scratch garden or intercept all API calls in a test browser. The app loads a plant at `#at-{id}` and fetches the garden at `#pollen-{id}`. Use the [discovered plant](../../contract/samples/plant.ts) in both answers, with the third [flowering garden plant](../../contract/samples/garden.ts) as a branch donor.

1. At 360 px with reduced motion, inspect flower 7, the pod on 8 and the emerging bud 9. Only 7 should offer pollen. Tap a crowded cluster and use the nearby buttons. Check the select with keyboard alone. Neither selecting nor tapping a dry pod sends care or collects seeds.
2. Choose pollen for 7, then the other plant’s mutated branch as donor. Confirm the recipient before submitting. Check the body for `flower: 7`, the current flowering, `onBranch: false`, `fromBranch: true`, donor ID and request ID. Drop the response and retry. The request ID should be identical. Return a plant with a pod assigned to 7 and check its position.
3. On the other plant open **Put pollen on it** with no selection. Choose the donor first, then branch flower 1. Refuse the POST with 409. Expect a fresh plant GET and the service sentence, with no second POST. Check an older flowering link and an empty `forPollen` list cannot submit.
4. With motion enabled, refresh during a pose change. The highlight should follow the flower. Advance the flowering number and confirm the selection clears.

### FE.3a — dense foliage and redraws

Use the FE.3 preview above. Compare **DNA · Winterwake 60%** with **DNA · Winterwake 70%** without editing the ID. Watch the two branch heads and their stem near the centre left. **DNA · Broad tree** should have lobed leaves in close-up. The three large examples omit appearance data. The preview uses Winterwake styling, white flowers and 22 ordinary heads on each shrub. The tree has its four supplied heads.

For comparable timings use production-bundled code in headless Edge at 360 × 520, 24 observations following four warm-ups. Time generation separately. Time drawPlant through SVG insertion and getBBox for the total, excluding paint. The 360 px row uses drawPlace with the flowering annual from inFlower.plants[2], both shrubs and the tree, three warm-ups and 20 observations. Compare with new flowering numbers to force cache misses. Count PlantPicture DOM replacements over three 1.2 s transitions for shrub growth and droop on the tree and annual. These counts measure updates, not displayed frames.

### FE.2 — traits found by breeding

For [request 0002](../../contract/requests/0002-eight-new-looks.md), run `npm run dev` and open `/preview/`. Keep the plant ID fixed and allow the drawing to settle between samples. These examples use invented traits, so no breeding or garden changes are needed.

| Samples | What to check |
| --- | --- |
| Weeping stems, Corkscrew stems, Twisted shrub | Leaves, flowers and stubs stay on the curved stems. |
| Shimmering petals, Waiting for the full moon, Full moon | The highlights remain visible with reduced motion. Only mature, unspent flowers fold shut. |
| Moon-sensitive branch, Bred traits together | The branch follows its own traits and shares the plant's daylight. |
| Crystal sap | Look for crystals at six cut stalks and one branch stub. |
| Following the sun · morning and evening | The stem leans left in the morning and right in the evening. |
| Rattling pods, Popping pods | Tap one dry pod or activate **Tap dry pods** by keyboard. With reduced motion, expect a brief highlight. Neither action makes sound or collects seeds. |

The garden and plant views approximate the east-west direction from the server time and the longitude of the garden cell. The greenhouse, night and observations without location context use a neutral pose. Moon opening comes from the service. The Journal and replay retain the recorded traits without inferring a historical sun position. Sap appears only at cuts the drawing can locate.

## 4. Before asking for a review

In `web/`:

```
npm run typecheck
npm test
npm run build
```

`npm run build` puts the page where the API of the same folder serves it. Stop the API, start it from `arboretum-b` in a window with the same two settings, and open http://127.0.0.1:5100. The browser's console must show no "Content Security Policy" message.

From the repository root, this shows what changed outside `web/`. Only a request in `contract/requests/` belongs there:

```
git diff --name-only origin/main...HEAD -- . ':!web'
```

Then go through every screen of the built page by hand, at 360 and 412 pixels wide and on a full-size window, by day and by night:

| Screen | Try |
| --- | --- |
| Sign in | A wrong password, then the right one |
| Garden (`#garden`) | Water all, feed all, open a plant, a free place |
| A plant (tap one) | Water, feed, prune, rename, move, choose another place, take out and "Keep it", a ripe pod, pollen between two in flower, a dead one |
| Journal and replay | Add, edit and delete a note; play, pause and drag the replay; make a guess on a young plant |
| Family | A plant with and one without parents |
| Seed shelf (`#seeds`), planting (`#new`) | Take a seed, plant one |
| Notices (`#notices`), settings (`#notice-settings`) | Dismiss one, change a choice |
| Herbarium (`#herbarium`), past plants (`#past`), place (`#place`) | Open each |
| No connection | Stop the API with a plant open: within a minute the page says so and its buttons look off. Start it again: they come back |

Do it once more with the keyboard alone, and once with reduced motion on. If you can run axe, run it on every screen.

## Goldenbough review

Run `npm run dev` in web and open `/preview/`. Choose each Goldenbough entry. The 150.1 and 180 cm plants use [API fixtures](../../contract/samples/tree.ts). The 320, 560 and 800 cm examples use their own shared IDs and structural genes, fill missing appearance from the ceiling plant and open every head for stress testing. Use the preview selector to set the ID. Check j3e Autumn maple for canopy depth and Front bed for flower shading.

At 360 × 740 and 1366 × 900, compare the plant plate and four garden tiles. Use the FE.4 picker with fixture eligibility for structural trees. Check the pollen link for branch flower 1, ceiling flower 12 and spent flower 0. Find the busiest head centres with withinReach. Tap there, then compare all pages with the in-range set at the browser's actual click coordinates. Touch emulation can round the centre to whole CSS pixels. Verify each button is at least 44 px high, page backwards, and select the last candidate by keyboard. Check canopy clearance with resting shoot points and leaf tips, allowing for side planting and lamps separately.

For redraw comparisons, time drawPlant or four drawPlace calls through SVG insertion and getBBox. Run four warm-ups then 24 samples per case with a frame between draws. Vary the flowering number for cache misses and hold it constant for repeat draws. The latter reuse identical compound SVG output in FE.4b. Pool three runs of 24 samples. Record median and p95 separately, excluding final paint. Use a mixed row from 180 to 800 cm and four mature plants with distinct IDs. Separately count PlantPicture redraws over a change of droop from 0 to 0.1 with motion enabled.

## FE.5c environment review

From `web/` with dependencies installed, run the following with Node and Edge. The path shown uses j3e's installed Playwright Core. Another installed copy of its `index.mjs` works too. The runner builds a local fixture in memory and blocks network requests. Run each command alone on an idle machine.

```
node scripts/verify-environment.mjs ../../arboretum-j3e/web/node_modules/playwright-core/index.mjs
node scripts/verify-environment.mjs ../../arboretum-j3e/web/node_modules/playwright-core/index.mjs --crossing
```

The first command saves stills and results.json in `node_modules/.cache/environment/`. Use `--visual` to skip timings, or `--layout` for a separate layout.json run without sustained animation. Each refresh advances a fresh fixture by one minute. The second records crossing.json for freezes, thaws and interrupted precipitation. Use `--diagnose` separately to compare initial and repeat entry and inspect unchanged plant artwork after a freeze. The fixture loads the real GardenView with synthetic observations. At 360 × 740 and 1366 × 900, check the mixed bed and eight mature Goldenboughs with distinct IDs. Use three fresh page contexts, four warm-up refreshes and 24 measured refreshes in each. Observe the outdoor clock's datetime mutation after H3 resolution. The greenhouse updates earlier. Time construction and updates through forced layout, excluding the script load, network and final paint. Measure crossing the freezing point separately, with two warm-ups and 12 samples. For each load and width, sample gusts and rain for 17 seconds each and reduced motion for two seconds. Count weather style updates separately from browser frame callbacks.

Compare Kyoto on 31 August 2026 with j3e v1.49's starting Vista under reduced motion. Open the weather menu, choose First light, Sunbreak, Fog bank, Shower and Moonrise in turn, close the menu and capture each view. The grid uses corresponding local times with approximate cover and visibility. Only the environment varies. These fixtures do not simulate seasonal growth. The two cameras and artistic weather controls differ, so inspect the lighting, cloud layers and depth visually.

## FE.6 spatial integration checks

Use the [handoff](HANDOFF.md) for branch selection and [Current](CURRENT.md#fe6-integration-notes) for scope. From the workspace containing the worktrees, check the two baselines before editing.

```powershell
git -C arboretum-fe3 status -sb
git -C arboretum-fe3 log -6 --oneline
git -C arboretum-fe3 branch -a --contains 2744269
git -C arboretum-fe3 diff --stat HEAD..origin/main -- contract
git -C arboretum-j3e status -sb
git -C arboretum-j3e rev-parse --short HEAD
```

Read the new soil sample and [request 0014](https://github.com/iLeKtraN/VirtualArboretum/blob/aee2be8/contract/requests/0014-show-the-soil.md) on main. From the updated main baseline, rerun the baseline from the implementation worktree's `web/`. Use Node 22+ and `npm ci` for a fresh checkout or changed lockfile. The isolated build avoids clearing the API's served directory.

```powershell
npm test
npm run build -- --outDir node_modules/.cache/fe6-build
```

### Compare the spatial reference

Use the existing j3e preview on port 5198 if available. To start a local reference from `arboretum-j3e/web`, use its installed dependencies and keep generated caches outside the reference worktree where possible. The candidate has no spatial route yet.

```powershell
$env:ARBORETUM_API = 'http://127.0.0.1:5100'
npm run dev -- --host 127.0.0.1 --port 5198 --strictPort
```

Open [Vista](http://127.0.0.1:5198/preview/spatial/) and [Seedlings](http://127.0.0.1:5198/preview/spatial/?growth=seedlings). Check Vista, Pond, Entrance and Inside, then inspect Autumn maple and Front bed. In Seedlings choose Plants → Offspring → Honeycomb 8. Compare Focus and Natural at low angles. Use the trial's `web/docs/VERIFICATION.md` and the existing `.spatial/reference` for the twelve reviewed views. Run any trial tools that write output in a disposable copy. Preserve the original images and local addendum. Spatial npm scripts belong to the trial until explicitly ported.

### Check the candidate

- Use the scratch setup in §3 for authenticated checks. Confirm the API and database ports before any care action. Never target the live garden. For mobile review, package a self-contained fixture with mock actions and label simulated observations.
- Verify eight outdoor roots and four benches with empty, occupied and no-map gardens. Refresh, reorder plants, rename, transplant and resize. Check stable IDs and geometry, movement between roots and soil staying at its numbered place. Confirm empty-place moisture is available without relying on colour.
- Check all 22 plant-language examples at 0.001 cm where coordinates are supplied. Compare all three Goldenbough ages and both greenhouse samples. Exercise 44 CSS px flower choices, overlap, branch identity, stale selection and pollen conflicts. Check keyboard focus, screen-reader alternatives, reduced motion, touch orbit, pinch recovery and the fallback after WebGL loss.
- Verify current weather under the API's security header as in §4. Inspect cloud masks, rain and snow with the browser console open. The FE.5c runner uses intercepted same-origin scripts, styles and images under the policy in `PageFiles.cs`. Run with `--visual` to check `img-src` violations and PNG decoding. Check the production build separately. Keep the policy intact.
- Compare cold entry, refresh, freezing, sustained walks and inspection at the same viewport and hardware settings. Separate GPU rendering, browser callbacks and weather updates. Check repeated entry and exit for abandoned frame loops, listeners and GPU resources. Record physical phone results separately from emulation.
