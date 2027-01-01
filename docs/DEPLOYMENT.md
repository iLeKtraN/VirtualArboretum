# Deployment

Status: the container set-up is built and was tried on a scratch database on 2026-12-25. It doesn't run anywhere yet.

## Constraints

- Self-hosted .NET 10 and SQL Server, with no cloud-only dependencies (proposed in the handoff, to confirm). This matches Colin's other work.
- Much cheaper persistent hosting is one of the reasons the project became feasible again; keep running cost low.
- One person must be able to deploy, back up, upgrade and recover it.
- Phase 1 runs as a single process plus one SQL Server database.

## Target environment (Assumption, to confirm)

Settled in `adr/0026-hosting.md`: Colin's main PC while developing, reached with Tailscale (below); later a separate PC with containers and SQL Server Express. The table is kept until that PC is set up.

| Item | Proposal | Alternatives |
| --- | --- | --- |
| Host OS | TBD | Windows Server + IIS; Linux + Kestrel behind a reverse proxy; Docker Compose |
| Runtime | .NET 10 (ASP.NET Core, Kestrel) | |
| Database | SQL Server (Express or Developer for Phase 1) | |
| Front end | Static files built from `web/`, served by the API host | Separate static host |
| TLS | Reverse proxy or IIS certificate | |
| Scheduler | None. The API itself looks once a minute for plants with news (`PlantWatch`), so it must keep running between visits: on IIS, always-running with no idle time-out. If it stops, notices are only late | |

## Local development

TBD once the solution exists. Expected shape:

```
# database (ADR 0006); connection string in user secrets:
#   (the hash is read only until the first gardener has an account, at the first start with migration 0031. After that the page
#    changes the password. If it is lost: dotnet run --project src/VirtualArboretum.Api -- new-password --environment Development,
#    or on the host: docker compose run --rm -it api new-password)
#   dotnet user-secrets set ConnectionStrings:VirtualArboretum "Server=localhost,1433;Database=VirtualArboretum;User ID=Claude.ai;Password=<your password>;TrustServerCertificate=True" --project src/VirtualArboretum.Migrations
#   (set once; normal runs need db_ddladmin + db_datareader + db_datawriter in VirtualArboretum,
#    granted to login Claude.ai 2026-12-10; --create-database also needs server-level dbcreator)
#   (foreign keys, e.g. migration 0003, also need REFERENCES ON SCHEMA::dbo; checked 2026-12-10:
#    Claude.ai already had it, nothing granted. If missing on a rebuilt server:
#    GRANT REFERENCES ON SCHEMA::dbo TO [Claude.ai]; ADR 0011 Decision 3)
#   (the runner calls dbo.load_gene_catalogue, so it also needs EXECUTE ON SCHEMA::dbo; granted as sa
#    2026-12-10 before 0005. On a rebuilt server, before the first run:
#    GRANT EXECUTE ON SCHEMA::dbo TO [Claude.ai]; ADR 0013 Decision 3)
#   (0032 also needs ALTER on the database, for snapshot isolation. On 2027-01-01 it was granted as sa for that run and revoked:
#    GRANT ALTER ON DATABASE::VirtualArboretum TO [Claude.ai]; later REVOKE ... FROM)
#   (after the scripts the runner loads catalogue/gene-catalogue.vNNNN.json in order; a loaded
#    version file is never edited: copy it to the next version number instead)
#   (--database is required and must match the connection string's database; the runner prints the
#    target and also checks DB_NAME() after connecting, so a scratch run can't reach the real database)
dotnet run --project src/VirtualArboretum.Migrations -- --database VirtualArboretum --dry-run
dotnet run --project src/VirtualArboretum.Migrations -- --database VirtualArboretum
# manual fallback: sqlcmd -S localhost -d VirtualArboretum -b -i db/migrations/NNNN_description.sql

# api: two settings, once, in its own user secrets
#   dotnet run --project src/VirtualArboretum.Api -- hash-password      (asks for a password, prints the hash to store)
#   dotnet user-secrets set Gardener:PasswordHash "<the hash>" --project src/VirtualArboretum.Api
#   dotnet user-secrets set ConnectionStrings:VirtualArboretum "<connection string>" --project src/VirtualArboretum.Api
#   (it needs db_datareader, db_datawriter and EXECUTE ON dbo.remove_gardener only; it stops at start-up if a migration is missing)
#   for notices on a phone, three more. Without them everything else works:
#   dotnet run --project src/VirtualArboretum.Api -- push-keys          (prints a pair of keys; make them once)
#   dotnet user-secrets set Push:PublicKey "<public key>" --project src/VirtualArboretum.Api
#   dotnet user-secrets set Push:PrivateKey "<private key>" --project src/VirtualArboretum.Api
#   dotnet user-secrets set Push:Contact "<https: or mailto: address>" --project src/VirtualArboretum.Api
#   (the contact goes to Google, Apple or Mozilla with every message, in case something is wrong with them;
#    with new keys every device has to be added again)
#   (build the page first, so the API has it to serve; again after every change to it)
cd web && npm install && npm run build && cd ..
#   (keep the lone --: without it the API starts in Production and doesn't read the user secrets)
dotnet run --project src/VirtualArboretum.Api -- --environment Development      # then open http://localhost:5000

# working on the page: changes show at once, and requests go to the API on port 5000, which must be running too
cd web && npm run dev
#   (notices on a device only work in the built page. Browsers allow them on https, and on http only for localhost on the
#    same computer, so a phone needs the page to be hosted with https first)
```

## On a phone, from the main PC

Tailscale puts an https address in front of the API that only the gardener's own devices can open (ADR 0026, 2A). The API keeps listening on `localhost` only.

1. Install [Tailscale](https://tailscale.com/download) on the PC and the phone, and sign in to both with the same account.
2. In Tailscale's [list of machines](https://login.tailscale.com/admin/machines), open the PC's menu, choose "Edit machine name", untick "Auto-generate from OS hostname" and name it `arboretum`. **Do this before the next step:** the name goes into a public list of certificates for good, and the computer's own name may say whose it is.
3. With the API running, on the PC: `tailscale serve --bg 5000`. The first time it shows a link to allow https certificates. Then it prints the address, `https://arboretum.<your network>.ts.net`. It comes back by itself after a restart.
4. For notices, stop the API and store the three settings. Keys are made once; with new ones, every device has to be added again:

   ```powershell
   $api = 'src/VirtualArboretum.Api'
   dotnet run --project $api -- push-keys | Where-Object { $_ -match '^(Push:\w+)\s+(\S+)$' } |
     ForEach-Object { dotnet user-secrets set $Matches[1] $Matches[2] --project $api | Out-Null }
   dotnet user-secrets set Push:Contact 'mailto:<an address>' --project $api
   ```

   All three have to be there, or the API doesn't start. Start it again.
5. Open the address on the phone. The browser's menu can add it to the home screen. Under Notices, "Choose your notices", add the phone.

Tailscale has to be on to open the page, but not to get notices. `tailscale serve status` shows what is served and `tailscale serve reset` ends it.

## Configuration

- Settings in `appsettings.json` with environment overrides; secrets (connection strings) in user secrets locally and environment variables on the host. Never commit secrets.

- `Plants:TimeZone` in the API's `appsettings.json` decides when the plants' day is (06:00 to 18:00 there). Set it before the first real seed is planted: a later change alters days a living plant is still to be caught up on.
- On the host the API needs `ConnectionStrings__VirtualArboretum` and `Gardener__PasswordHash`, and for web push `Push__PublicKey`, `Push__PrivateKey` and `Push__Contact`, outgoing HTTPS to the push services, and a page served over HTTPS. Outside development its sign-in cookie is sent over HTTPS only.
- To set a gardener's place the API asks `power.larc.nasa.gov` over HTTPS, once for each new hexagon. No key is needed. If that is blocked or down, setting a new place fails with a message and everything else works.
- With a plant outdoors it also asks `api.open-meteo.com` over HTTPS, about 4 times a day and at start. It asks once more for the time zone of each new place. No key is needed. If that is blocked or down, weather is made up, and the log says "No new weather". A start can then take up to a minute.
- Only on the host: `Host__KeysFolder` keeps the keys that protect the sign-in cookie, so that an update doesn't sign every device out. `Host__LogsFolder` writes log files. `Host__BackupsFolder` is where to look for the last good backup; the API's user has to be able to read it. `Host__RemovedFolder` is where the numbers of removed gardens are kept, beside the backups; the API's user has to be able to write there. `Host__IsBehindProxy` takes the visitor's address from the program in front, so that visitors don't share one limit on password tries; only use it where nothing else can reach the API.

## Database migrations

- Forward-only numbered scripts in `db/migrations/`, applied in file-name order by the DbUp runner `src/VirtualArboretum.Migrations` (ADR 0006), journal `dbo.schema_version`. Never edit a script once applied; add a new one. On the host and in CI the connection string comes from `ConnectionStrings__VirtualArboretum`. `--create-database` is for scratch and CI databases only. Every run names its target with `--database <name>`; the runner refuses when that differs from the connection string's database or from `DB_NAME()` once connected (added 2026-12-10 after a scratch run reached the real database).

## The arboretum's own computer

Everything is in `deploy/` (ADR 0026): `compose.yaml` describes the containers, `.env` holds the settings and secrets, `backup.sh` and `login.sh` run inside containers. The same commands work on Linux and in PowerShell on Windows. Run them in `deploy/`.

**What it needs:** an Intel or AMD processor, 4 GB of memory, about 10 GB of disk, Git, and Docker: Docker Engine on Linux, or Docker Desktop on Windows. With Docker Desktop, turn sleep off, let Docker start at sign-in, and let the computer sign in by itself after a restart.

| Container | Does |
| --- | --- |
| `database` | SQL Server 2025 Express. Can't be reached from outside |
| `migrations`, `login` | Run at each `up` and end: apply migrations as `sa`, then give the API a login that only reads and writes data and can remove a guest who left |
| `api` | The API and the page, on this computer's port 5000 only |
| `backup` | Backs up every night and checks each backup |

### Setting it up

1. Clone the repository, and in `deploy/` copy `.env.example` to `.env`. Fill in the two database passwords.
2. `docker compose build`
3. `docker compose run --rm --no-deps -it api hash-password`, and put what it prints in `.env`. For notices do the same with `push-keys`.
4. Set `BACKUP_COPY_FOLDER` in `.env` to a folder on another drive or computer.
5. `docker compose up -d`, then open http://localhost:5000/health on this computer. It says `Healthy`.
6. Put Tailscale in front as in "On a phone": name the machine first, then `tailscale serve --bg 5000` (with `sudo` on Linux).

### Moving the plant here

1. Stop the API on the old computer, so that nothing changes any more, and back up its database.
2. Copy the `.bak` file to `deploy/backups/` here, and `removed/removed-gardens.txt` into `deploy/backups/removed/` if there is one.
3. `docker compose stop api`, then `docker compose exec backup bash /scripts/backup.sh restore <file>`, then `docker compose up -d`.
4. Look at the plant and its history. Only then turn the old API off for good: two running copies would live two different lives.

Devices have to be added again for notices, because the address is a new one.

## Release procedure

In `deploy/`, one after the other:

```
git pull
docker compose build --pull
docker compose pull database
docker compose exec backup bash /scripts/backup.sh now
docker compose up -d
```

Then open `/health`, and look at the plant. `docker compose pull database` brings SQL Server's own updates. If a new version doesn't work, go back to the commit before, build and start again. If a migration was applied, restore the backup made just before as well.

## Backup and recovery

- Every night after 3:00 the whole database is backed up to `deploy/backups/`. A night that was missed is made up for once the computer is on.
- Each backup is restored under another name, checked with `DBCC CHECKDB` and read before it counts. A copy then goes to `BACKUP_COPY_FOLDER`. Both are kept for 14 days.
- Backups aren't encrypted, since Express can't. `.env` isn't in them: keep a copy of it in a password manager.

| What happened | What to do |
| --- | --- |
| Something is wrong in the database | `docker compose stop api`, `docker compose exec backup bash /scripts/backup.sh restore <file>`, `docker compose up -d`. A damaged file is refused before anything is touched, and what was there is backed up first |
| The computer or its drive is lost | Set up as above on another one, with the saved `.env`, and restore the newest file from the copy folder. **First copy `removed/removed-gardens.txt`** from there to `deploy/backups/removed/`, or guests who left come back |
| Only the containers are gone | `docker compose up -d`. The data is in volumes. **Never** use `docker compose down -v`: it deletes them |

**Somebody who left** is in the backups for up to 14 days more, and in one kept by hand for as long as it is kept. `deploy/backups/removed/removed-gardens.txt` holds the random numbers of removed gardens and nothing else. Keep it: as the API starts it removes again whatever a restore brought back. Somebody who asked to leave after the backup has to ask again (KNOWN-GAPS G38).

What the gardener did after the backup is lost with a restore. The plant is then caught up from the backup's moment as if nobody had cared for it since.

## Monitoring

- `docker compose ps` shows each container's state. `api` is unhealthy when it can't reach its database, `backup` when the last good backup is more than 26 hours old.
- `/health` answers `Healthy`, or `Unhealthy` with status 503. It needs no sign-in and says nothing else.
- The API's log is one file a day in the `logs` volume, kept for 14 days: `docker compose exec api ls /data/logs`. `docker compose logs <container>` shows the others.
- The gardener gets a notice when the last good backup is more than 26 hours old, and again every 7 days while that lasts (ADR 0027). `docker compose logs backup` says what went wrong. The first look is an hour after the API starts.
- Nobody is told when the API or the computer is down (KNOWN-GAPS G20); the page not opening says so.
