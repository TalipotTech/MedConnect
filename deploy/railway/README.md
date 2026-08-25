# deploy/railway/ — Railway deployment (Phase 4)

> Written 2026-08-25 (Phase 4.2/4.3; DECISIONS #20). The image was verified locally before
> touching Railway: built from [`MedConnect.API/Dockerfile`](../../MedConnect.API/Dockerfile),
> run as Production against the compose Postgres/Mongo with `PORT=7080` — migrate + seed flags,
> role login, upload to `/data/uploads` as the non-root user, image proxy 200, Serilog file
> under `/data/logs`, container healthcheck `healthy`.

## Service layout (one Railway project)

| Service | Source | Notes |
|---|---|---|
| **api** | This repo, **Root Directory = `MedConnect.API`** (Dockerfile auto-detected) | Attach the volume at `/data`. Railway injects `PORT`; the entrypoint binds `0.0.0.0:$PORT` |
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
(`${{Postgres.VAR}}` = value of `VAR` on the service named `Postgres` — adjust the name to
match your service):

| Variable | Value | Replaces (local) |
|---|---|---|
| `ConnectionStrings__Postgres` | `Host=${{Postgres.RAILWAY_PRIVATE_DOMAIN}};Port=5432;Database=${{Postgres.POSTGRES_DB}};Username=${{Postgres.POSTGRES_USER}};Password=${{Postgres.POSTGRES_PASSWORD}};Maximum Pool Size=100;Timeout=60;Command Timeout=180` | user-secret `ConnectionStrings:Postgres` |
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
| `Serilog__WriteTo__1__Args__path` | `/data/logs/medconnect-.log` — points the file sink at the volume (container FS is ephemeral). Alternative: disable the file sink entirely with `Serilog__WriteTo__1__Name=Console` (console-only; Railway captures stdout) | appsettings `logs/medconnect-.log` |

Not needed on Railway (inert without them): `GCP__*`, `VertexAI__*` beyond defaults
(model names ship in appsettings), `Database__UseCloudSqlSocket` (defaults false — the gate
exists precisely so Railway's `Production` env never triggers the Cloud SQL rewrite),
`Twilio__*` (OTP not live).

## Volume

**One volume on the api service, mounted at `/data`** — holds both `uploads/` (Storage) and
`logs/` (Serilog). The Dockerfile pre-creates both dirs owned by the non-root `app` user
(uid 1654). If writes fail with permission errors after Railway mounts over `/data`, set the
service variable `RAILWAY_RUN_UID=0` (known Railway volume-ownership workaround) — try without
it first.

## First deploy, step by step

1. Create the Railway project → add the **postgres** service (image `postgis/postgis:16-3.4`,
   variables + volume as above). Wait until it's running.
2. Add the **api** service from the GitHub repo (branch `restart/railway-postgres`),
   Root Directory `MedConnect.API`. Add the volume at `/data`. Paste the variable table.
3. First boot: watch logs for `MIGRATE_ON_STARTUP: 1 pending migration(s): 20260820234318_InitialPostgres`,
   `✅ Database migrated`, `✅ Database seeding completed`.
4. Generate a public domain for the api service → smoke test:
   `GET /health` → `Healthy`; `POST /api/auth/login` (phone `9876543210` / `Doctor@123`) → 200;
   `GET /api/AiModels/available` → 5 models; upload via `POST /api/ocr/prescription` → file
   lands under `/data/uploads`, `GET /api/images/file/prescriptions/<name>` → 200.
5. Redeploy/restart once to confirm the volume persists uploads across deploys.
6. (4.6) Deploy Flutter web to Vercel/Netlify → add its origin as `CORS__AllowedOrigins__7`.

## Rollbacks / provider portability

Everything above is env-var-only. The same image runs on GCP (see `../gcp/README.md`) or
anywhere else; flip `Database__Provider` / `Gemini__Mode` / `Storage__Provider` and swap
connection strings — no rebuild required beyond the registry push.
