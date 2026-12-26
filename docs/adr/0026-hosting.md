# 0026. Hosting

Date: 2026-12-25 · Status: **Accepted** 2026-12-25 (Colin): 1A, Colin's main PC, while developing; then 1C, a separate PC Colin already has; 2A, 3A, H1 to H6

Closes A8 (`KNOWN-GAPS.md`) and settles how milestone 1.11 is met.

## Context

Phase 1 is done when the page runs on Colin's own host at an https address (SPEC §9, U1), works on a real phone (W6), sends a notice to one (W7), and a backup has been restored (K3). The phone criteria wait for hosting, because browsers only allow notices on an https page.

What it has to do:

- Run one .NET program and one SQL Server 2025 database, for one gardener.
- Stay on. When it is off the page can't be opened and notices are late. The plant itself is safe: it is caught up on the next visit.
- Reach out to Google's, Apple's or Mozilla's push service. Nothing has to reach in except the gardener.
- Cost little and be run by one person. No cloud-only services.

What was measured or looked up on 2026-12-25:

- SQL Server needs an x64 processor and at least 2 GB of memory. The cheaper Arm servers are out.
- The Developer editions are not licensed for production. **Express** is free, with up to 50 GB a database and 4 cores. All database and API tests pass on Express 2025 in a container held to 2 GB; it used about 0.7 GB.
- Express has no job scheduler and no compressed or encrypted backups, so the nightly backup needs a scheduler of its own.
- Microsoft supports the SQL Server container on Linux hosts only. On Windows it works, as it has here, but without their support.

## Decision 1: where it runs

| Option | For | Against |
| --- | --- | --- |
| **A. Colin's PC** | Free. The database and the plant are already there. Quickest way to a phone | Only works while the PC is on and awake, and Docker Desktop normally starts only once someone signs in to Windows. Updates and restarts interrupt it |
| **B. A rented Linux server** | Always on, and doesn't depend on home power or internet. The set-up Microsoft supports | About $5 (4 GB) to $10 (8 GB) a month at OVHcloud, in Oregon or Virginia. Prices rose in 2026: 4 GB at Hetzner in the US is now about $38. One more machine to keep updated and secured |
| **C. A small computer at home, always on** | Always on, no monthly fee, data stays at home | Buying one if there is none spare. Also has to be kept updated. Depends on home power and internet |

## Decision 2: how the phone reaches it

| Option | For | Against |
| --- | --- | --- |
| **A. A private network with Tailscale** | Nobody else can even open the sign-in page. Gives an https address without a domain or an open port at home. Free for personal use, up to 6 people | The Tailscale app has to be on, on each device, to open the page. Android runs only one VPN at a time. Others can't visit without joining. The computer's name ends up in a public list of certificates, so it needs a neutral one |
| **B. A public address** | Opens anywhere without an app. Needed once others visit (Phase 4) | A domain, about $10 a year (an estimate). The sign-in page is open to attack from the whole internet, behind one password. At home it needs an open port |
| **C. A public address through Cloudflare Tunnel** | Like B, with no open port at home | Like B, and all traffic passes through Cloudflare |

Notices reach the phone in all three, also while Tailscale is off. Opening the plant from one needs it on.

## Decision 3: how it is installed

| Option | For | Against |
| --- | --- | --- |
| **A. Two containers, described by one file (Docker Compose)** | The same on Windows and Linux, so moving is copying a backup and one file. Restarts by itself. The database already runs this way | Needs an image to be built for the API |
| **B. A Windows service** | No image. Starts without anyone signing in | Windows only, and the database is in Docker anyway |
| **C. IIS** | Familiar on Windows servers | Windows only, the most to set up, and has to be told not to stop the program when idle |

## Recommendation

**1A, 2A, 3A.** It costs nothing, puts the plant on the phone soonest, and shows it to nobody else. Because of 3A, moving to a rented server or a small computer later takes a backup, a copy and a restore, which K3 has us practise anyway.

**Colin's choice, 2026-12-25:** the main PC for now, and later a separate PC that Colin already has. So it goes in two steps:

1. **Now, on the main PC:** the API and database stay as they run today, with only Tailscale put in front, so that the page and notices can be tried on a phone (W6, W7). Nothing moves.
2. **Then, on the separate PC:** the containers of 3A with Express, backups and monitoring, and the plant moves there. This is what meets U1 and K3. Linux on it is recommended, because that is what Microsoft supports for the database container, and it starts without anyone signing in. Docker Desktop on Windows is acceptable too (asked by Colin); that PC then has to sign in by itself after a restart and never sleep. Decided when it is set up. It needs an x64 processor and at least 4 GB of memory.

**Before that choice, the advice was:** it depends on the PC being on most of the time. If it sleeps at night or is off while Colin is away, 1B is the better choice, still with 2A and 3A: a plant that asks for care needs to be heard when the gardener isn't at the desk.

2B or 2C comes back with Phase 4, together with accounts for others.

### Smaller points

| # | Rule |
| --- | --- |
| H1 | The host, which is the separate PC, runs Express. The container on the main PC stays for development. The plant moves over by backup and restore |
| H2 | A full backup every night, checked, kept for 14 days, with a copy on another machine or drive. Since Express can't encrypt it, the place it is copied to must be private |
| H3 | The keys that protect the sign-in cookie are kept in a volume, so that an update doesn't sign every device out |
| H4 | The API only listens on the host itself. The visitor's address is taken only from the program in front of it |
| H5 | `/health` says whether the API reaches its database. Logs go to files that are kept for 14 days |
| H6 | The API's database login can only read and write data. Migrations use another one |

## One-person test

One file to start everything, one script to update and one to back up. Tailscale renews the certificate. Left to do by hand: updates now and then, and a restore test a few times a year.

## Consequences

- To build once accepted: the API's image, the Compose file, H3 to H5, the backup and update scripts, and the release, backup and monitoring parts of `DEPLOYMENT.md`.
- New: Docker Compose, and Tailscale outside the program. Neither is something the code depends on.
- Moving the real plant needs Colin's go-ahead at that moment, with a verified backup first.
- Accepting this closes A8, and with it A1 (the stack).

## Sources

- [SQL Server 2025 editions](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025), [requirements on Linux](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-setup)
- [Tailscale plans](https://tailscale.com/pricing?plan=personal), [Serve](https://tailscale.com/docs/reference/tailscale-cli/serve.md), [certificates](https://tailscale.com/docs/how-to/set-up-https-certificates.md)
- [Cloudflare Tunnel set-up](https://developers.cloudflare.com/tunnel/setup)
- Prices: [OVHcloud US](https://us.ovhcloud.com/vps/) (from $4.54 and $8.50 with a year's commitment), [by month](https://bestusavps.com/reviews/ovh/), [Hetzner](https://stackrates.ai/hosting/hetzner/)
- [Docker Desktop starting without a sign-in](https://forums.docker.com/t/start-docker-desktop-on-windows-without-login/137012)
