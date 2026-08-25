# MIGRATION_PLAN.md — MedConnect restart

> Status legend: ⬜ pending · 🔄 in progress · ✅ done · ⏭️ deferred
> The agent updates this file as steps complete. **Active phase: 4 — 4.1–4.4 done, 4.5 rehearsed locally & awaiting the human Railway deploy (deploy/railway/README.md); then 4.6 Flutter web → Vercel.** Phases 0/1/3 closed; Phase 2 code done (2.5 live OCR test deferred on Gemini billing). Session handoff: `docs/HANDOFF.md` (pre-Phase-3 snapshot)

## Phase 0 — Run locally again (SQL Server, zero code change)

Goal: see the app work after the 7-month gap. Cloud SQL is gone (billing), so the DB is fresh + seeded.

- ✅ 0.1 Inventory: agent explores repo, produces `docs/RUNBOOK.md` (how to run, what exists, gaps found) — done 2026-08-17
- ✅ 0.2 `docker-compose.local.yml`: SQL Server 2022 container (dev password via `.env`, git-ignored) — done 2026-08-17; container `medconnect-sqlserver` healthy on host port 51433 (see DECISIONS #10)
- ✅ 0.3 Point local connection string at the container (user-secrets / `.env`, NOT appsettings.json edits) — done 2026-08-17: `dotnet user-secrets init` (csproj gained `<UserSecretsId>`), `ConnectionStrings:SqlServer` → `127.0.0.1,51433` / `sa` / `.env` password, all other options identical to the committed string
- ✅ 0.4 `dotnet ef database update` → schema created; existing T-SQL `DatabaseSeeder` runs AS-IS (Doctor + Pharmacy only — do NOT extend it); register Admin/Lab/Patient manually via `POST /api/auth/register` for the walkthrough — done 2026-08-17. Gotcha: migration 4 must be applied by hand via new `database/ChangeProviderIdToInt_fresh_db.sql` (see RUNBOOK §1b, DECISIONS #11); all 6 migrations now applied, 5 users exist
- ⏭️ 0.5 (Mongo ✅ / Claude credits deferred 2026-08-21 by user decision — not blocking Phase 1) Wire local AI keys via user-secrets: `Claude:ApiKey` (new key ✅ set 2026-08-17, authenticates against `/v1/models`; **org has no credit balance yet** → live calls 400 until credits are added), `ConnectionStrings:MongoDB` ✅ 2026-08-18 → local `medconnect-mongo` container (`mongodb://localhost:27017/medconnect`); `/api/AiModels/available` 200 in 2.7 s, cache indexes created. Atlas only needed for Phase 4, `Gemini` temporarily still Vertex OR skip OCR testing until Phase 2
- ✅ 0.6 API runs at :5000, Swagger loads, `/health` OK — verified 2026-08-17 (`/health` → 200 Healthy; `POST /api/auth/login` → 200 for all 5 roles). Note: done before 0.5 — no AI keys set yet, so AI endpoints will still fail
- ✅ 0.7 Flutter web runs, Quick Login works for all 5 roles, walk through each dashboard — done 2026-08-17 (all 5 land on the right dashboard, 0 console errors). Required 2 minimal compile fixes (app did not build) — RUNBOOK §1c. 🔴 Discovered `medconnect_app/lib/` is git-ignored/untracked (`.gitignore:15`) — **decision pending** (DECISIONS #12)
- ✅ 0.8 (code done 2026-08-17; live-call verification pending credits on the new key — DECISIONS #14) Fix retired Claude model IDs — **this is a code change, not just config**: `Services/AiModelConfigService.cs` hardcodes the retired catalog (`claude-3-haiku-20240307`, `claude-3-sonnet-20240229`, `claude-3-opus-20240229`) and `Claude:Models:*` in appsettings is never read. Update the catalog to current model IDs (verify names at docs.claude.com) AND make `AiModelConfigService` read `Claude:Models:*` from config with the (updated) hardcoded values as fallback. Also update `Claude:Model` / `Claude:DiagnosisModel` in appsettings and grep the whole repo for `claude-3` literals (`ClaudeUsageMonitorService` pricing table, `MedicineInfoService.cs:430`, service-constructor fallbacks).
- ✅ 0.9 Feature audit: reconcile spec docs against actual code → `docs/FEATURE_AUDIT.md` (see Prompt 0.6) — done 2026-08-17: ~190 spec files + 80 root docs classified; corpus is ~75% duplicates (4 copies of the Suhamai-v2 tree); Phase 5 backlog B1–B13 derived; secrets-in-docs scrub list (§2)
- ✅ 0.10 Write findings (what's broken/forgotten) into `docs/RUNBOOK.md` — done 2026-08-17 (RUNBOOK §5; §1e explains the two remaining 0.5 inputs)

## Phase 1 — PostgreSQL migration

- ✅ 1.1 (2026-08-21) Add `Npgsql.EntityFrameworkCore.PostgreSQL`; keep `Microsoft.EntityFrameworkCore.SqlServer` referenced
- ✅ 1.2 (2026-08-21; DECISIONS #16) `Database:Provider` config flag — **currently declared in appsettings but NEVER READ anywhere**. Implement reading it: `UseNpgsql`/`UseSqlServer` switch in `Program.cs` + design-time factory (this is new handling, not an extension of existing handling)
- ✅ 1.3 (2026-08-21) Archive SQL Server migrations → `Migrations_SqlServer_Archive/` (csproj `<Compile Remove>`); generate fresh Npgsql initial migration. The T-SQL `Services/DatabaseSeeder.cs` moves to `Migrations_SqlServer_Archive/` too (see 1.5b)
- ✅ 1.4 (2026-08-21 — audit AND fixes done, see docs/DAPPER_AUDIT.md; cache repos turned out to be Mongo, n/a) Audit Dapper repositories for T-SQL-isms → file-by-file checklist in `docs/DAPPER_AUDIT.md` (scope: `Repositories/ProviderRepository.cs`, `Repositories/CommonRepositories.cs` ×3 repos, `EnhancedMedicineCacheRepository.cs`, `BasicMedicineCacheRepository.cs`; the seeder is **out of scope** — replaced in 1.5b)
      (look for: `TOP n` → `LIMIT`, `GETDATE()/GETUTCDATE()` → `NOW()`, `ISNULL` → `COALESCE`, `[bracket]` identifiers → none/quotes, `NVARCHAR` casts, `SCOPE_IDENTITY()` → `RETURNING id`, `DATEADD/DATEDIFF`, `CHARINDEX` → `POSITION`, bit `1/0` vs `true/false`, `OFFSET/FETCH` → `LIMIT/OFFSET`, string concat `+` → `||`)
      ⚠️ Gotcha (hit live 2026-08-21): any hand-run or scripted DML against the SQL Server side that touches `patients` fails with Msg 1934 unless `QUOTED_IDENTIFIER` is ON — the table has a spatial index on `Location`. `sqlcmd` defaults it OFF: always pass `-I` (ADO.NET/EF/Dapper connections are unaffected — they default it ON). Applies to any Phase 1 data-export/compare scripts run via sqlcmd; Postgres has no equivalent problem.
- ✅ 1.4b (2026-08-21) Introduce a single `IDbConnectionFactory` that respects `Database:Provider` (returns `NpgsqlConnection` or `SqlConnection`) and route all 4 Dapper repositories through it — today each repository reads `ConnectionStrings:SqlServer` and builds its own connection independently (`ProviderRepository.cs:35`, `CommonRepositories.cs:26,127,259`)
- ✅ 1.5 (2026-08-21; postgis/postgis:16-3.4, host port 55432 — native 5432 clash) Postgres 16 service added to `docker-compose.local.yml`; migrate, seed, run
- ✅ 1.5b (2026-08-21) Replace the T-SQL seeder with an idempotent C# seeder using the EF model + the app's own password hasher (BCrypt, same as `AuthController`), seeding **all 5 roles** (Admin, Doctor, Pharmacy, Lab, Patient with the CLAUDE.md §5 credentials), provider-neutral. Old T-SQL seeder archived per 1.3
- ✅ 1.6 (2026-08-21) Full smoke test on Postgres — 5 role logins, profile, consultations, AiModels, Dapper provider get/nearby (PostGIS distance verified end-to-end incl. geography write via register), INSERT..RETURNING validated. ⏭️ scan flow + live medicine info remain blocked by deferred credits/Vertex (same as 0.5) — retest when Phase 2 lands
- ✅ 1.7 (2026-08-21) Log decision + any Dapper gotchas in `docs/DECISIONS.md`

## Phase 2 — Vertex AI → Gemini API key

- ✅ 2.1 (2026-08-21) `Gemini:Mode` = `ApiKey` | `VertexAi` config flag; default `ApiKey`
- ✅ 2.2 (2026-08-21) New `GeminiApiClient` targeting `https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` (key via `x-goog-api-key` header, not query string). Same request shape. **Models: user decided Gemini 3 series** — Flash `gemini-3.7-flash` (stable), Pro `gemini-3.1-pro-preview` (3-series Pro is preview-tier as of Aug 2026; swap in config when stable) — DECISIONS #17
- ✅ 2.3 (2026-08-21) `GeminiOcrService`, diagnosis services, refinement service route through the flag; Vertex path stays compiled (inside `GeminiApiClient`)
- ✅ 2.4 (2026-08-21) Replace legacy `gemini-1.5-pro` string references (MongoModels.cs, ConsultationService.cs, DiagnosisService.cs) with configured model names — plus every hardcoded `gemini-2.5-*` in OcrRefinementController / DoctorPrescriptionService / PrescriptionScanService
- 🔄 2.5 OCR smoke test with a real prescription image. Key set 2026-08-25 and **transport verified live**: direct `generativelanguage` call with `x-goog-api-key` reached billing and returned a well-formed 429 `RESOURCE_EXHAUSTED: prepayment credits depleted` (auth/endpoint/model id all correct — bad key would 401/403, bad model 404). **Blocked on the AI Studio project's billing**: top up at ai.studio/projects OR create a key in a free-tier project. Test images: git-tracked `testfiles/` dir (user-confirmed 2026-08-25). Test explicitly SKIPPED for now by user decision; run when billing is topped up — procedure + expected output in `docs/HANDOFF.md` §3
- ✅ 2.6 (2026-08-21) n/a on inspection — no Vertex-only DI existed (the Program.cs Vertex client was always a TODO comment); GCS StorageClient is Phase 3

## Phase 3 — Storage abstraction

- ✅ 3.1 (2026-08-25) `IFileStorage` interface (UploadAsync, OpenReadAsync/DownloadAsync, DeleteAsync, ExistsAsync, GetPublicOrProxyUrl) — accepts object paths, proxy URLs, or historical storage.googleapis.com URLs, so pre-migration records keep resolving
- ✅ 3.2 (2026-08-25) Implementations: `LocalDiskStorage` (default `./data/uploads`, path-escape guard, git-ignored; Railway volume via `Storage:LocalPath`), `GcsStorage` (CloudStorageService logic preserved verbatim incl. ACL fallback + signed URLs), `R2Storage` stub (NotImplementedException + TODO)
- ✅ 3.3 (2026-08-25) `Storage:Provider` = Local (default) | GCS | R2; `ImagesController` gains generic `/api/images/file/{**path}` proxy (legacy per-folder routes kept, now proxy-backed); all 9 consumers moved off `ICloudStorageService` (removed) onto `IFileStorage`; GCS SDK client only resolved when GCS selected
- ✅ 3.4 (2026-08-25) Smoke test on `Local`: Doctor login → `POST /api/ocr/prescription` with `testfiles/prescription.jpg` → file stored `data/uploads/prescriptions/{guid}.jpg` → proxy GET 200 image/jpeg, **sha256-identical bytes**; path-traversal rejected (404/405); legacy route 200. ⏭️ the OCR leg still 429s (Gemini billing, same as 2.5) — endpoint degrades cleanly

## Phase 4 — Deployment

- ✅ 4.1 (2026-08-25) Restructure: 10 GCP artifacts → `deploy/gcp/` (git mv, history kept) + `deploy/gcp/README.md` (per-file purpose + config-only road back); Android script → `deploy/android/`. **app.yaml sanitized** — it carried the burned SQL password / Mongo URI / JWT key; loud placeholders + required-env-var comment now (DECISIONS #19)
- ✅ 4.2 (2026-08-25) Railway `MedConnect.API/Dockerfile`: multi-stage sdk→aspnet 8.0, non-root (image `app` user, uid 1654 — a `useradd` collides!), `--urls http://0.0.0.0:${PORT:-8080}`, curl HEALTHCHECK on /health, /data pre-created. Old Flex Dockerfile+start.sh (bundled cloud_sql_proxy) archived to deploy/gcp/. **Verified locally**: container ran as Production vs compose Postgres/Mongo on PORT=7080 — migrate+seed, login, upload to /data/uploads as non-root, proxy 200, Serilog to /data/logs, healthcheck healthy
- ✅ 4.3 (2026-08-25) `deploy/railway/README.md`: service layout, **PostGIS decision** (custom service from postgis/postgis:16-3.4, NOT the stock template — DECISIONS #20), full env-var table incl. keyword-pair `ConnectionStrings__Postgres` composed from `${{Postgres.*}}` references, MIGRATE_ON_STARTUP/SEED_TEST_USERS flags, Serilog-to-volume override, first-deploy steps. No railway.toml needed (Root Directory = MedConnect.API, Dockerfile auto-detected)
- ✅ 4.4 (2026-08-25) Standard `UseCors` from `CORS:AllowedOrigins` (7 localhost dev origins committed; deployed origins via `CORS__AllowedOrigins__N` env vars); hand-rolled App Engine middleware + catch-all OPTIONS route archived verbatim in `deploy/gcp/notes.md`. Cloud-SQL rewrite now requires `Database:Provider=SqlServer` AND `Database:UseCloudSqlSocket=true` (default false; set in deploy/gcp/app.yaml). Bonus (DECISIONS #18 watch item): Local storage emits **relative** `/api/images/file/...` URLs; Flutter `ApiConstants.resolveMediaUrl` + 3 screen fixes (incl. removing a hardcoded App Engine host in consultation_detail). Verified as ASPNETCORE_ENVIRONMENT=Production locally: Postgres boot w/o rewrite, login, preflight+ACAO for localhost:3000, unknown origin gets no ACAO, proxy serves Phase-3 file, fresh upload returns relative path
- 🔄 4.5 Everything prepared and locally rehearsed (image, flags, README steps 1–5); **the actual Railway deploy is a human step** (dashboard/CLI login) — follow deploy/railway/README.md. Code-side 4.5 work (MIGRATE_ON_STARTUP / SEED_TEST_USERS) done 2026-08-25
- ⬜ 4.6 Flutter web → Vercel/Netlify (fixes the old PWA cache problem: hashed assets, sane cache headers); `api_constants.dart` reads base URL cleanly per build
- ⬜ 4.7 End-to-end smoke test on the deployed URL, all 5 roles
- ⬜ 4.8 Update `docs/RUNBOOK.md` with deploy commands

## Phase 5 — Resume features (separate planning; do not start)

> Backlog source of truth: `docs/FEATURE_AUDIT.md` §3 (B1–B13).

- ⏭️ Doctor prescription workflow polish · Lab role completion · Patient views
- ⏭️ Mediscribe patient-chat port onto suhamai.com (against this API)
- ⏭️ Kerala directory pages (programmatic SEO) · medicine search
- ⏭️ Security hardening sprint: rotate ALL committed secrets, authorize minimal-API endpoints + 4 controllers, refresh-token store/rotation/`tokenType` check — **must complete before any public marketing push**
