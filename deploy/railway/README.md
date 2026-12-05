# deploy/railway/ — Railway deployment (Phase 4)

> Written 2026-08-25 (Phase 4.2/4.3; DECISIONS #20). The image was verified locally before
> touching Railway: built from [`MedConnect.API/Dockerfile`](../../MedConnect.API/Dockerfile),
> run as Production against the compose Postgres/Mongo with `PORT=7080` — migrate + seed flags,
> role login, upload to `/data/uploads` as the non-root user, image proxy 200, Serilog file
> under `/data/logs`, container healthcheck `healthy`.

## Service layout (one Railway project)

| Service | Source | Notes |
|---|---|---|
| **api** | **Current: `railway up` from `MedConnect.API/`** (CLI upload, no GitHub link — DECISIONS #22). Later GitHub option: Root Directory = `MedConnect.API` (Dockerfile auto-detected) | Attach the volume at `/data`. Railway injects `PORT`; the entrypoint binds `0.0.0.0:$PORT` |
| **postgres** | **Custom service from image `postgis/postgis:16-3.4`** + its own volume at `/var/lib/postgresql/data` | ⚠️ NOT the stock Postgres template — see below |
| *(external)* MongoDB Atlas M0 | cloud.mongodb.com | Free tier; creation steps in `docs/RUNBOOK.md` §1e (new credentials, never the burned ones) |
| *(later, 4.6)* web | Vercel/Netlify | Flutter web; its URL joins `CORS__AllowedOrigins__N` when it exists |

## ⚠️ PostGIS — why the stock template won't do

The EF schema maps 7 `geography` columns and `InitialPostgres` runs
`CREATE EXTENSION IF NOT EXISTS postgis`. Railway's stock template runs a **plain `postgres`
image**: the PostGIS packages are not installed, so `CREATE EXTENSION` fails regardless of
privileges (missing `postgis.control`, not a GRANT problem). **Decision: deploy the database as
a custom service from `postgis/postgis:16-3.4`** — the exact image/tag the local compose file
uses, so local and Railway schemas are provably identical (DECISIONS #20).

Privileges: connect as the bootstrap user created by `POSTGRES_USER` — it owns the database and
is superuser inside the container, so the migration's `CREATE EXTENSION IF NOT EXISTS` executes
fine (verified by the local container run, which applies the identical migration as that user).

Configure the postgres service variables:

```
POSTGRES_DB=medconnect
POSTGRES_USER=medconnect
POSTGRES_PASSWORD=<generate a fresh one>
PGDATA=/var/lib/postgresql/data/pgdata
```

Volume: mount at `/var/lib/postgresql/data`. No public networking needed — the api service
reaches it over Railway private networking at `postgres.railway.internal:5432` (hostname =
service name).

## api service — full environment variable table

Railway hands out `postgres://user:pass@host:port/db` URLs; **Npgsql wants keyword-pair
format**, so `ConnectionStrings__Postgres` is composed explicitly from reference variables
(`${{postgres.VAR}}` = value of `VAR` on the service named `postgres` — the name is
case-sensitive; name the DB service exactly `postgres` or adjust every reference):

| Variable | Value | Replaces (local) |
|---|---|---|
| `ConnectionStrings__Postgres` | `Host=${{postgres.RAILWAY_PRIVATE_DOMAIN}};Port=5432;Database=${{postgres.POSTGRES_DB}};Username=${{postgres.POSTGRES_USER}};Password=${{postgres.POSTGRES_PASSWORD}};Maximum Pool Size=100;Timeout=60;Command Timeout=180` | user-secret `ConnectionStrings:Postgres` |
| `ConnectionStrings__MongoDB` | `mongodb+srv://<user>:<pass>@<cluster>.mongodb.net/medconnect?retryWrites=true&w=majority` (Atlas M0, fresh creds) | user-secret / local container URI |
| `Database__Provider` | `Postgres` | appsettings default (set explicitly anyway) |
| `Gemini__Mode` | `ApiKey` | appsettings default |
| `Gemini__ApiKey` | the AI Studio key | user-secret `Gemini:ApiKey` |
| `Claude__ApiKey` | the Anthropic key | user-secret `Claude:ApiKey` |
| `Jwt__SecretKey` | **NEW value — generate at deploy**: `openssl rand -base64 48` (never the committed placeholder, never the burned app.yaml value) | user-secret `Jwt:SecretKey` |
| `Jwt__Issuer` | `MedConnect.API` | appsettings default |
| `Jwt__Audience` | `MedConnect.Mobile` | appsettings default |
| `Storage__Provider` | `Local` | appsettings default |
| `Storage__LocalPath` | `/data/uploads` | appsettings `./data/uploads` |
| `CORS__AllowedOrigins__7` | first deployed web origin (e.g. `https://<app>.vercel.app`) — appsettings already ships indexes 0–6 (localhost dev origins); continue numbering __8, __9 for custom domains | appsettings array |
| `ASPNETCORE_ENVIRONMENT` | `Production` (also baked into the image) | — |
| `MIGRATE_ON_STARTUP` | `true` — runs `Database.Migrate()` at boot. Fine for a single instance; alternative: leave `false` and run `dotnet ef database update` from a workstation against a temporarily-public connection string | — |
| `SEED_TEST_USERS` | `true` **for this first deploy** (still testing); flip to `false` before real accounts exist | Development seeds implicitly |
| `Serilog__WriteTo__1__Args__path` | `/data/logs/medconnect-.log` — points the file sink at the volume (container FS is ephemeral). Console sink (index 0) stays on, so Railway's log viewer still gets everything. ⚠️ "Console-only" can't be done with env vars: `WriteTo` is an array and overrides can't delete an entry — renaming index 1 to `Console` just prints every line twice | appsettings `logs/medconnect-.log` |
| `Serilog__WriteTo__1__Args__retainedFileCountLimit` | `7` — keeps a week of daily files so logs can't fill the volume | appsettings `30` |
| `Swagger__Enabled` | `true` for the pilot (Swagger is otherwise Development-only); set `false` before public launch — it advertises every endpoint, including the known-unauthenticated minimal APIs | — |

Not needed on Railway (inert without them): `GCP__*`, `VertexAI__*` beyond defaults
(model names ship in appsettings), `Database__UseCloudSqlSocket` (defaults false — the gate
exists precisely so Railway's `Production` env never triggers the Cloud SQL rewrite),
`Twilio__*` (OTP not live).

## Service settings (dashboard → api → Settings)

> Not in a `railway.json`: Railway (CLI 5.77, Nov 2026) marks Config-as-Code files deprecated —
> "existing files keep working until 2026-12-01" — in favour of `.railway/railway.ts` IaC, which
> takes ownership of project config. Not adopted mid-pilot (DECISIONS #22); dashboard settings persist.

- **Healthcheck Path = `/health`**. Railway ignores the Dockerfile `HEALTHCHECK` (that one only
  serves local `docker run`); its own check gates each deploy — the new container must return
  200 on `/health` before traffic switches. First boot runs migrate + seed, still well inside
  the default 300 s timeout.
- **Watch Paths** (optional): `/MedConnect.API/**` so commits that only touch docs/Flutter
  don't redeploy the API.
- **Replicas = 1**: `MIGRATE_ON_STARTUP` assumes a single instance, and so does the volume.

## MongoDB Atlas — network access

Railway gives Hobby-plan services **no fixed outbound IP** (static egress IPs are a Pro-plan
feature), so the Atlas IP access list can't be narrowed to Railway:

1. Atlas → Network Access → Add IP Address → **`0.0.0.0/0`** ("allow from anywhere"). If you
   later move to Railway Pro with static egress, replace it with those IPs.
2. Compensate with credentials: Database Access → a **new** user (never the burned
   `Talipot@123` one — it is public in this repo's history), autogenerated password,
   role **readWrite on `medconnect` only** (not Atlas admin).
3. URI: Connect → Drivers → copy the `mongodb+srv://` string, insert `/medconnect` before
   the `?`. If the password has `@ : / ? # [ ]`, percent-encode it (Atlas's autogenerated
   passwords are alphanumeric, so prefer those).
   CLI route actually used (2026-12-05, DECISIONS #23) — creates the least-privilege user and sets
   the variable without the password ever being printed (run from `MedConnect.API/`):
   `$pw = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24)).ToLower(); atlas dbusers create --projectId <id> --username medconnect-railway --password $pw --role readWrite@medconnect; "mongodb+srv://medconnect-railway:$pw@<cluster-host>/?retryWrites=true&w=majority&appName=Cluster0" | railway variables --service api --set-from-stdin ConnectionStrings__MongoDB; Remove-Variable pw`
   ⚠️ `atlas clusters connectionStrings describe` prints the host only — no credentials.
4. Symptom of a missing allowlist entry: boot hangs ~30 s then `MongoDB.Driver.TimeoutException`
   / `A timeout occurred after 30000ms selecting a server` in the api logs.

## Volume

**One volume on the api service, mounted at `/data`** — holds both `uploads/` (Storage) and
`logs/` (Serilog). The Dockerfile pre-creates both dirs owned by the non-root `app` user
(uid 1654), but **Railway mounts volumes root-owned**, hiding those dirs — confirmed on the
first deploy (`UnauthorizedAccessException: Access to the path '/data/uploads' is denied`).
**Required: service variable `RAILWAY_RUN_UID=0`.** The container then starts as root, the
entrypoint `chown`s `/data`, `/data/uploads`, `/data/logs` to `app` and `exec setpriv
--reuid=app` into dotnet — the API process still runs as uid 1654 (verified locally with a
root-owned volume + `--user 0`). Plain `docker run` (no override) starts as `app` directly.

## First deploy, step by step

All from `MedConnect.API/` (the CLI stores the project link per folder; CLI ≥ 5.77):

1. `railway init --name medconnect`
2. postgres (password generated straight into the variable, never printed):
   `$pg = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24)).ToLower(); railway add --service postgres --image postgis/postgis:16-3.4 --variables "POSTGRES_DB=medconnect" --variables "POSTGRES_USER=medconnect" --variables "POSTGRES_PASSWORD=$pg" --variables "PGDATA=/var/lib/postgresql/data/pgdata"; Remove-Variable pg`
   then `railway service link postgres` + `railway volume add --mount-path /var/lib/postgresql/data`.
   Logs should end with `database system is ready to accept connections`.
3. api: `railway add --service api` (Empty Service); variables with
   `railway variables --service api --skip-deploys --set "K=V" ...` — use **single quotes** in
   PowerShell around values containing `${{postgres.…}}` (`${…}` is PowerShell variable syntax);
   secrets via stdin: `<generator> | railway variables --service api --skip-deploys --set-from-stdin Jwt__SecretKey`.
   `railway service link api` + `railway volume add --mount-path /data`.
   Set `RAILWAY_RUN_UID=0` (see Volume).
4. Deploy: `railway up --service api --ci` (uploads the folder — filtered by `.gitignore` +
   `.railwayignore`, which keeps the local GCP SA key off Railway — and builds the Dockerfile).
   Then `railway domain --service api`.
5. First boot: watch logs for `MIGRATE_ON_STARTUP: 1 pending migration(s): 20260820234318_InitialPostgres`,
   `✅ Database migrated`, `✅ Database seeding completed`.
6. Smoke test — `./deploy/railway/Smoke-Test.ps1 -BaseUrl https://<domain>` covers:
   `GET /health` → `Healthy`; `GET /swagger` → UI (needs `Swagger__Enabled=true`);
   `POST /api/auth/login` for all 5 roles (JSON field is `phone`) → 200;
   `GET /api/AiModels/available` → 5 models; upload via `POST /api/ocr/prescription` → file
   lands under `/data/uploads`, `GET /api/images/file/prescriptions/<name>` → 200.
7. Restart both services (`railway service restart --service <name> --yes`) to confirm volumes
   persist: postgres logs `Database directory appears to contain a database; Skipping
   initialization`; a previously uploaded file still proxies 200.
8. (4.6) Deploy Flutter web to Vercel/Netlify → add its origin as `CORS__AllowedOrigins__7`.

## Rollbacks / provider portability

Everything above is env-var-only. The same image runs on GCP (see `../gcp/README.md`) or
anywhere else; flip `Database__Provider` / `Gemini__Mode` / `Storage__Provider` and swap
connection strings — no rebuild required beyond the registry push.
