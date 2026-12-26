# 0027. A notice when backups fail

Date: 2026-12-25 · Status: **Accepted** 2026-12-25 (Colin chose 1A and 2A; the smaller points are accepted with the pull request that builds them)

Closes G20 (`KNOWN-GAPS.md`) for backups. Builds on ADR 0016 (notices) and ADR 0026 (hosting).

## Context

The host backs up every night and proves each backup by restoring it. If that stops working, it shows only in `docker compose ps`, where nobody looks. The day it matters is the day the drive fails.

After each good backup the `backup` container touches `backups/last-good`. The time of that file is all there is to know: it gets old when a backup fails, when the second copy can't be written, and when the container doesn't run at all.

Every notice so far is about a plant. This one is about the arboretum itself.

## Decision 1: what notices it

| Option | For | Against |
| --- | --- | --- |
| **A. The API looks at `last-good` once an hour** | Reuses the list, the gardener's choices and the sending to devices. Also notices a backup container that has stopped | Can't say anything when the API or the computer itself is down |
| B. The backup script writes the notice into the database | Knows the reason | A second place with the rules for who hears what, written in SQL in a script. Silent when the container has stopped, or the database is what failed |
| C. An outside service that expects a sign of life every day and sends an email without it | The only one that also notices a dead computer | An account with someone else, who learns when the computer is on. One more thing to look after |

A and C can be combined.

## Decision 2: how it fits with the notices

| Option | For | Against |
| --- | --- | --- |
| **A. A new category "The arboretum", with one kind "Backup failed", level important** | Shows up in the settings by itself, and can be turned off. Goes to devices by default, as "important" does | A migration (0012) that adds two lookup rows |
| B. Under the existing category "Care" | One row less | That category is about the plant. Someone who mutes care would also mute this |
| C. Only a line on the page, no notice | No migration | Not heard unless the page is open |

## Recommendation

**1A, 2A.** One small job in the API, two rows and no new parts. A dead computer is left out on purpose: the page not opening says so, and the plant is caught up afterwards. 1C can be added later without changing any of this.

### Smaller points

| # | Rule |
| --- | --- |
| B1 | It is told once the last good backup is more than 26 hours old, the same line as the container's health check. A night missed because the computer was off is made up for first: the first look is an hour after the API starts |
| B2 | Told once, and again every 7 days while it lasts. When a good backup comes in between, a message still waiting to be sent is called off. There is no notice that all is well again |
| B3 | Title: "Backups have stopped". Text: "The last good one was 2 days ago. Look at the backup container's log on the host." If there never was one, it says so |
| B4 | The API sees the backups folder read-only, and only on a host with the setting `Host:BackupsFolder`. Without it nothing changes, so not on the main PC |
| B5 | The gardener's rules count as for any kind: this kind, then its category, then everything. Rules for one plant don't apply |

## One-person test

It takes work away: nobody has to remember to look.

## Consequences

- Migration `0012_backup_notice.sql`: category `arboretum` (sort 40) and kind `backup_failed` (sort 130). Lookup rows only.
- The API stops at start-up when its kinds don't match the database (ADR 0011), so migration and program are updated together. On the separate PC the update steps do that. **On the main PC the migration has to be applied, with a backup first, before the API is started again from the new version.**
- `NoticeWriter` can write a notice without a plant.
- Spec §7.6 gains a line and goes to v1.1.0. G20 stays open only for a computer that is down.
