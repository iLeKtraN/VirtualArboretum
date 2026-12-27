# UI trial brief

Written 2026-12-26 for an AI agent (or person) who has not worked on this project before. Colin wants to compare the page as it is (**version A**, on `main`) with another design (**version B**, on a branch of its own). Read this first, then `AGENTS.md`, then `docs/SPEC.md` §7. Where this brief and `AGENTS.md` differ, this brief wins for the trial.

## 1. The task

Give the page of Virtual Arboretum a new design, without changing what it does. Colin then uses both versions with the same plants and picks one, or parts of one.

**What the page is.** A garden of up to twelve slow-growing plants that one gardener looks in on, mostly from a phone, for a minute or two at a time. The appeal is delight and patience, not efficiency. The plants are the main thing on every screen. The page around them should feel calm.

**Who uses it.** One person, Colin, on an Android phone first and a computer second.

**What B should do.** Show a clearly different direction, not small adjustments to A. Colin hasn't set one. Before building, propose two or three directions in a few sentences each, with the colours and fonts, and let Colin choose.

## 2. What may change

| Part | In the trial? |
| --- | --- |
| `web/src/page/page.css` | **Yes.** Start here: colours, type, spacing, borders, layout |
| Fonts and pictures of your own, in `web/` | **Yes**, bundled with the page (§4) and with a licence that allows it |
| `background_color` and `theme_color` in `web/public/app.webmanifest` | **Yes**, to match the new background |
| The order and grouping of what is on a screen: the files in `web/src/page/` that build views | **Yes, with care** (§3), in commits separate from the CSS |
| `web/src/page/api.ts`, `device.ts`, `lastLook.ts` and `web/worker/` | **No.** They talk to the server and the device |
| `web/src/drawing/` | **No.** It shows the plants' genes, and its botanical style is a settled decision (ADR 0024) |
| Wording, including `words.ts` | **No.** Otherwise the comparison is about two things at once. Suggest changes in the pull request |
| Addresses such as `#seeds` in `main.ts`, new features, new screens, removed functions | **No** |
| New npm packages or a CSS framework | **No.** They need a decision record first |
| Anything outside `web/` | **No.** If something there seems to be in the way, stop and ask Colin |

`AGENTS.md` asks for an approved spec before code, a changelog entry, and an updated handoff. For the trial, this brief is the approval, and your notes go in the pull request. Leave `CHANGELOG.md` and `docs/` alone.

## 3. What the code relies on

The page is plain TypeScript without a framework. Each view is built by functions that also handle its buttons, refreshing and keyboard focus, so the look and the behaviour share files. No test covers the views: **a broken button doesn't make a test fail.**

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
| Everything in `web/src/drawing/picture.css` | The plants' movement. The code waits for the animation called `fall` |

**Keep these behaviours.**

- `[hidden] { display: none !important; }` stays. Without it, buttons that aren't on offer appear.
- An empty `.status` or `.problem` takes no room but must not be `display: none`, or screen readers miss the message.
- `.only-spoken` is text for screen readers: out of sight, never removed.
- Buttons that are off have `aria-disabled="true"`, not `disabled`. They need to look off.
- The page refreshes itself every minute. Keep each view's `close()` and what it stops.
- Outdoors has 8 places and the greenhouse 4, drawn so that neighbours share the ground. `.bed` has four columns for that reason.
- A replay and the garden's beds stay light at night on purpose: each has its own time of day.

**Keep it usable by everyone** (SPEC §7.7). A meets WCAG 2.2 AA, and B must too:

- Text contrast of at least 4.5:1, or 3:1 for large text, by day and by night.
- Colour is never the only sign.
- Everything works from a keyboard, with a focus outline that can be seen.
- Buttons and links outside running text stay at least 2.75rem high.
- The `prefers-reduced-motion` and `forced-colors` rules stay, and cover any new movement.

## 4. What the server blocks

The API serves the built page with a strict security policy: everything must come from the page's own address. `npm run dev` **doesn't apply it**, so these seem to work there and then fail in the built page:

- Fonts, styles, scripts and pictures from other sites, such as Google Fonts.
- `data:` pictures, also inside CSS.
- `style="..."` attributes and `<style>` elements. Setting `element.style.width` from code is fine.

Don't change the policy. Check the built page as in §6.

## 5. Setting up

**Never use the real arboretum.** It holds a living plant and its history, and care can't be undone. On Colin's PC the real API runs on port 5000 and the real database on port 1433. The trial has its own of both, on ports 5100 and 14333. Never use `--environment Development` for the trial: it reads stored settings that lead to the real database.

You need Git, Docker, the .NET SDK 10 or later, and Node 22 or later. The steps below were tried on Linux on 2026-12-26. They haven't been tried on Windows.

### Branches

This brief has to be on `main` first, because the steps use files that came with it.

```
git worktree add ../arboretum-a origin/main
git worktree add -b ui-trial/b ../arboretum-b origin/main
```

Work in `arboretum-b` only. A second design gets a branch of its own from `main`, such as `ui-trial/c`. Merge `main` into the branch at least weekly, because other work on the page goes on there.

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
npm run dev -- --host 127.0.0.1 --port 5181 --strictPort     # version A; use 5182 for version B
```

Open http://127.0.0.1:5181 and http://127.0.0.1:5182 in Chrome or Edge. One sign-in counts for both.

- Write `127.0.0.1`, not `localhost`. Browsers share cookies between ports, so signing in to the trial on `localhost` signs that browser out of the real arboretum there.
- Without `ARBORETUM_API` the page asks port 5000, the real one. If you see a sign-in that refuses the trial password, stop and check that first.
- Both show the same plants: watering one in A waters it in B.

To see night at any time, run `document.documentElement.toggleAttribute('data-night')` in the browser's console. It lasts until the next refresh, at most a minute.

## 6. Before asking for a review

In `web/`:

```
npm run typecheck
npm test
npm run build
```

`npm run build` puts the page where the API of the same folder serves it. Stop the API, start it from `arboretum-b` in a window with the same two settings, and open http://127.0.0.1:5100. The browser's console must show no "Content Security Policy" message.

From the repository root, this must print nothing:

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

## 7. The pull request

Open it as a **draft** against `main`, titled "UI trial B: <the direction in a few words>". Don't merge it: only Colin decides that. It should have:

- the direction chosen, and why
- pictures of A and B side by side: garden, plant, journal and seed shelf, at phone size, by day and by night
- which files in `web/src/page/` changed besides the CSS, and why
- what you checked from §6, and what you couldn't check
- anything you wanted to change but this brief doesn't allow

## 8. Choosing

Colin uses both versions for a few days, doing the same things in each, and answers for each version:

1. Could I see at a glance which plant needs me?
2. Did watering and feeding take as few taps as before?
3. Did I look at the plants, or at the page around them?
4. Could I read everything on the phone, also at night?
5. Which one did I want to open again?

One person's answers aren't statistics, and needn't be. If B wins as a whole, its pull request is reviewed and merged. If only parts win, they go into a new, smaller pull request. If A wins, the branch is closed and nothing in the arboretum has changed.

Afterwards: `docker rm -f arboretum-ui-trial`, and `git worktree remove` for both folders.
