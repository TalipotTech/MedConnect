# HANDOFF.md — session report for the next agent

> Written 2026-11-29, updated 2026-12-05 (Atlas, Vercel web, Android APK) and 2026-12-11 (AI keys, pharmacy scan). Read this FIRST, then `CLAUDE.md`
> (rules, incl. §8 Mediscribe direction) → `docs/MIGRATION_PLAN.md` (checklist) →
> `docs/DECISIONS.md` (#16–#22, why). Branch: `restart/railway-postgres` — **pushed** to origin
> (repo is PUBLIC); `main` = pre-restart baseline `49fd656`, also pushed.

## 1. Where the project stands

| Phase | Status |
|---|---|
| 0 — run locally again | ✅ closed |
| 1 — PostgreSQL migration | ✅ closed; Postgres is the default provider, SQL Server behind `Database:Provider` |
| 2 — Vertex → Gemini API key | ✅ code done (`Gemini:Mode=ApiKey`, 3-series models); ✅ live OCR verified on Railway 2026-12-11 (billing enabled) |
| 3 — storage abstraction | ✅ closed; `Storage:Provider=Local` default, relative `/api/images/file/...` URLs |
| 4 — deployment | 🔄 **API on Railway + Atlas, web on Vercel (https://suhamai-web.vercel.app), Android APK built** (4.1–4.6, 4.8 ✅); pharmacy scan (OCR → save) ✅ 2026-12-11; open: **new Claude key** (401 since ≤12-11), Railway plan upgrade, APK on the pilot phone, pilot pharmacy's `provider-mvp` row, then Prompt 8 |
| 5 — features | ⛔ not started. **Mediscribe port** (DECISIONS #21, `docs/MEDISCRIBE_PORT.md`) starts only after Phase 4 is green |

**Business context**: a medical-store (pharmacy) pilot is ~mid-December 2026. It needs this API
on Railway (done) and the Flutter app reachable on an Android phone (APK built 2026-12-05 against Railway — install on the phone is the user's step).

## 2. Railway (live)

- Account: the user's personal Railway account (Talipot's trial expired). **Trial: $5 one-time / 30 days;
  services stop when it ends → upgrade to Hobby before the pilot.**
- Project `medconnect`, env `production`. Services: `postgres` (postgis/postgis:16-3.4, volume at
  `/var/lib/postgresql/data`, private only) and `api` (Dockerfile, volume at `/data`).
- URL: **https://api-production-042a5e68.up.railway.app** (Railway-generated; custom domain later).
- Deploy = `railway up --service api --ci` from `MedConnect.API/` (no GitHub link — user decision).
  It ships the working tree: commit first. Commands: `docs/RUNBOOK.md` §6. Procedure + full
  env-var table: `deploy/railway/README.md`.
- api variables set: keyword-format `ConnectionStrings__Postgres` from `${{postgres.*}}` references,
  `Database__Provider=Postgres`, `Gemini__Mode=ApiKey`, `Jwt__*` (fresh `Jwt__SecretKey`, set via
  stdin, never printed), `Storage__Provider=Local`, `Storage__LocalPath=/data/uploads`, Serilog file
  sink → `/data/logs` (7 files), `MIGRATE_ON_STARTUP=true`, `SEED_TEST_USERS=true`,
  `Swagger__Enabled=true`, `RAILWAY_RUN_UID=0`.
  `ConnectionStrings__MongoDB` = Atlas `Cluster0` as user `medconnect-railway` (readWrite@medconnect; DECISIONS #23).
  `Gemini__ApiKey` (billed project, ✅ 2026-12-11), `Claude__ApiKey` (worked 12-05, **401 invalid x-api-key
  on 12-11** — replace; DECISIONS #25/#26). `CORS__AllowedOrigins__7=https://suhamai-web.vercel.app` (2026-12-05).
- Verified 2026-11-29 with `deploy/railway/Smoke-Test.ps1`: /health, swagger json+UI, 5 role
  logins, upload → `/data/uploads`, proxy sha256-identical, all persisting across restarts of
  both services. 2026-12-11: 10/10 incl. the OCR upload; full pharmacy scan verified (DECISIONS #26).

## 3. Open items, in order

1. ~~4.5b Atlas~~ ✅ 2026-12-05 — verified: AiModels 200/5 models, OCR cache + medicine cache reads hit Atlas, no Mongo errors.
2. **4.5c** ✅ healthcheck path set (user). ⬜ **Upgrade Railway to Hobby before the pilot.**
3. ~~4.6~~ ✅ 2026-12-05 — web: https://suhamai-web.vercel.app (`deploy/web/README.md`, `./deploy/web/Deploy-Web.ps1`);
   Android: `medconnect_app/build/app/outputs/flutter-apk/app-release.apk` built with
   `--dart-define=API_BASE_URL=https://api-production-042a5e68.up.railway.app/api` (RUNBOOK §7). User: sideload on the pilot phone, log in as Pharmacy.
   Next prompt: **Prompt 8** (wrap-up & baseline tag) in `prompts/PROMPTS.md`.
4. ~~Gemini billing~~ ✅ 2026-12-11. **New Claude key** (user): create one in the Claude Console, set `Claude__ApiKey`
   on the api service, then check `GET /api/v1/prescription-scans/medicine/Colicaid/enhanced?refresh=true` returns real data.
   **Pilot pharmacy account**: its provider row needs `ProviderCode=provider-mvp` (the app's default) — DECISIONS #26.
5. Before real pharmacy accounts: `SEED_TEST_USERS=false`; before public launch: `Swagger__Enabled=false`,
   the Phase 5 security sprint, and rotation of every burned secret (repo is public — see #22).

## 4. Local environment (this machine)

- Containers: `medconnect-postgres` (host **55432**), `medconnect-mongo` (27017),
  `medconnect-sqlserver` (51433, fallback only). Run: `docker compose -f docker-compose.local.yml up -d postgres`
  → `cd MedConnect.API && dotnet run` → :5000.
- user-secrets hold the working local `ConnectionStrings:Postgres` — its password **differs from
  `.env`'s `POSTGRES_PASSWORD`** (the container volume was initialised with the user-secrets one).
  Use user-secrets when scripting against the local DB.
- Scratch DB `medconnect_railtest` exists in the local Postgres (container rehearsals); safe to drop.
- Vercel CLI 68.6 logged in as `talipottech`; `medconnect_app/.vercel/` links project `suhamai-web`.
- Railway CLI 5.77, logged in as the user's personal account. Atlas CLI 1.60 logged in (token expires; `atlas auth login` to refresh).

## 5. Traps that cost time this session

- Railway mounts volumes **root-owned** → non-root app can't write. Solved in the Dockerfile
  entrypoint (`RAILWAY_RUN_UID=0` → chown → `setpriv` to uid 1654). Don't "simplify" it away.
- Railway CLI: `service restart` needs `--yes` non-interactively (otherwise exits 1 / hangs);
  `logs` streams forever unless `--lines` is given; plain-text `volume list` can show stale
  attachment info — use `--json`.
- `atlas clusters connectionStrings describe` gives a URI **without credentials** → unauthenticated connection → misleading `user is not allowed to do action [createIndex]` (DECISIONS #23).
- Railway Config-as-Code (`railway.json`) is deprecated (cutoff 2026-12-01) → settings live in the dashboard.
- A browser sign-in on vercel.com does not log the Vercel CLI in — use `vercel login` (device code).
- `baseUrl.replaceAll('/api','')` breaks hosts starting with `api` — use `ApiConstants.apiOrigin`.
- PowerShell: `${{postgres.X}}` must be in **single quotes** (`${…}` is PS variable syntax).
- Git Bash MSYS path conversion mangles `-e K=/abs/path` for docker — use PowerShell (DECISIONS #20).
- swagger.json used to 500 (only the UI loaded) — fixed; if it regresses, look for `[FromForm] IFormFile`
  or duplicate DTO class names.
- `MedConnect.API/medconnect-sa-key.json` (GCP SA key, git-ignored) sits in the build context —
  excluded by `.dockerignore`/`.railwayignore`; keep it that way.
- Older traps still valid: `dotnet ef database update --no-build` right after `migrations add`
  applies nothing; Docker Desktop wedges after reboot (`wsl --shutdown`); login JSON field is `phone`.

## 6. Decisions still owned by the user

- DECISIONS #12 (`medconnect_app/lib/` ignore-rule cleanup); housekeeping deletions as their own task.
- When to fund Gemini/Claude; when to upgrade Railway; whether to move the project to a Talipot workspace.
- `CLAUDE_ADDENDUM.md` at the repo root is the user's paste source for CLAUDE.md §8 — left untracked.
