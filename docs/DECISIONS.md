# DECISIONS.md — append-only decision log (agent + human shared memory)

> Every AI agent (Claude Code, Copilot, future tools) appends here when a non-trivial
> choice is made. Never edit or delete past entries — append corrections instead.
> Format: date · decision · why · alternatives rejected · revisit-when.

---

## 2026-08-16 · Restart baseline decisions (pre-coded, from planning sessions)

**1. Database: migrate back to PostgreSQL (from SQL Server)**
- Why: zero production data = cheapest possible migration moment; SQL Server was chosen only for HIMS integration, now done via REST instead of shared DB; Postgres is free, light (256MB vs 2GB+ containers), first-class on Railway and every future cloud.
- Rejected: staying on SQL Server (licensing + hosting cost, weak Railway fit); Azure SQL free tier (adds a second cloud account for no product reason).
- Revisit when: a client demands SQL Server co-location — `Database:Provider` flag makes that a config change.

**2. AI transport: Gemini API key mode (from Vertex AI)**
- Why: identical models/prompts/output; removes GCP project + billing account dependency (the thing that killed the project); free tier covers testing.
- Rejected: keeping Vertex (requires GCP billing); switching OCR vendor (no quality reason — Gemini is top-tier for handwriting per our 2025 comparison).
- Revisit when: enterprise needs (VPC, data residency, tuning) — `Gemini:Mode=VertexAi` path preserved.

**3. Hosting: Railway (API + Postgres + volume), Vercel/Netlify (Flutter web)**
- Why: Railway plan already paid for; env-var config keeps binaries cloud-portable; Vercel fixes the PWA cache-staleness problem (hashed assets) that App Engine's no-store hack fought.
- Rejected: new GCP project (billing risk repeat), Azure fresh start (third billing relationship; only pull was managed SQL Server, mooted by decision 1).
- Revisit when: real scale/revenue — Dockerized app moves to Cloud Run / Container Apps in a weekend; `deploy/gcp/` preserved as the return path.

**4. Storage: pluggable IFileStorage — Local volume now, GCS/R2 selectable**
- Why: kills the public-GCS-bucket problem (prescription images were world-readable); Railway volume is fine for current scale; proxy-through-API pattern already exists (ImagesController).
- Revisit when: multi-instance scaling or CDN needs → R2 (10GB free, S3 API).

**5. HIMS stays separate, on SQL Server, integrated via REST only**
- Why: it's the revenue product being sold (WPF build for Dr Vinod in progress); shared-DB coupling breaks with the second client.

**6. Mediscribe: frozen as a product; its patient chat UI will be absorbed into suhamai.com against this API**
- Why: AI Studio build has client-side API key + Firestore, not productionizable as-is; two brands split marketing; the valuable part (Malayalam voice triage → doctor/pharmacy suggestions) becomes suhamai.com's front page in Phase 5.

**7. Known-compromised secrets acknowledged, rotation deferred to the Phase 5 security sprint**
- All credentials in git history (DB, Mongo, JWT key, Claude key) are treated as burned. New deployments use NEW values via env vars/user-secrets only. Hard gate: security sprint completes before any public marketing.

---

<!-- Agents: append new entries below this line -->

## 2026-08-17 · Phase 0.1 inventory complete — no new decisions; constraints discovered (see `docs/RUNBOOK.md`)

- **Confirmed** decisions 1–4 above are consistent with the code: `Database:Provider` exists but is never read; `Program.cs` hard-wires `UseSqlServer` and (Production only) rewrites the connection string for an in-container Cloud SQL Proxy — Phase 1.2 must replace that block, and Railway will run as `Production`.
- **Constraint for Phase 1**: T-SQL lives in more places than the Dapper repos — `Services/DatabaseSeeder.cs` is raw T-SQL (`IF NOT EXISTS`, `[brackets]`, `GETUTCDATE()`) and only seeds Doctor + Pharmacy; add it to the Dapper audit (1.4) and rewrite provider-neutral (or EF-based) so all 5 test roles seed on Postgres.
- **Constraint for Phase 0.8**: `Claude:Models:*` in appsettings is never read — `AiModelConfigService.cs` hardcodes the retired catalog; `MedicineInfoService.cs:430` hardcodes `claude-sonnet-4-20250514`. Fix must touch code, not just config.
- **Constraint for Phase 4.4**: `CORS:AllowedOrigins` config is never read (origins hardcoded in the App Engine workaround middleware). `.env.example` uses `Cors__`; real section is `CORS` — align to `CORS__AllowedOrigins__N`.
- **Kept as-is (per CLAUDE.md §6)**: the uncommitted Jan 18–21 `Flexible*Converter` additions in `EnhancedMedicineDTOs.cs` and the AuthController JWT-refresh hardening; the hand-rolled CORS middleware is archived (not deleted) in Phase 4.4.
- **Housekeeping deferred to its own task**: `repopack-output.txt`, ~28 MB stray built JS under `medconnect_app/`, `MedConnect.API/main_url_check.js`.

## 2026-08-17 · Phase 0.2 decisions (human)

**8. Phase 0 stays on SQL Server, minimal effort; T-SQL seeder used AS-IS**
- Why: Phase 0 is only a baseline walkthrough; Doctor + Pharmacy seeded users are enough. Extending the T-SQL seeder would be throwaway work.
- Consequence: Phase 1 adds step 1.5b — idempotent C# seeder on the EF model + the app's BCrypt hasher, all 5 roles, provider-neutral; the T-SQL script moves to `Migrations_SqlServer_Archive/`. Seeder removed from the Dapper audit scope (1.4).
- Rejected: fixing the seeder now (double work); switching Phase 0 straight to Postgres (loses the "see it work unchanged" baseline).

**9. `.env.example` CORS key casing changed `Cors__` → `CORS__` — cosmetic only**
- .NET configuration binding is case-insensitive, so `Cors__AllowedOrigins__0` would have bound to the `CORS` section anyway. Changed purely so the example visually matches `appsettings.json`. Not a bug.

**10. `docker-compose.local.yml` — SQL Server 2022 Developer edition, host port 51433**
- Why 51433: matches the committed `ConnectionStrings:SqlServer` default (`127.0.0.1,51433`), so Phase 0.3's user-secret only has to change credentials, not host/port; also avoids clashing with any local SQL Server on 1433 (the historical reason the proxy moved to 51433).
- Image `mcr.microsoft.com/mssql/server:2022-latest`, `ACCEPT_EULA=Y`, `MSSQL_PID=Developer` (free for dev). Password from `.env` (`SQLSERVER_SA_PASSWORD`), named volume for persistence, healthcheck via `sqlcmd`.
- Revisit: Phase 1.5 adds a `postgres:16` service to the same file; the `db` SQL Server service stays (flag-selectable) per CLAUDE.md §3.

**11. Phase 0.4 — EF migration 4 applied by hand-written SQL, not by fixing the migration**
- Problem: `20251225110840_ChangeProviderIdToInt` uses `AlterColumn` Guid→int IDENTITY; EF SqlServer provider throws for both `database update` and `migrations script`. The original team applied it manually (`database/ChangeProviderIdToInt.sql`), but that script fails on a fresh DB because the dependent indexes (`IX_provider_patient_links_ProviderId_PatientId`, `IX_prescription_refs_ProviderId`) still exist after migrations 1–3.
- Decision: add `database/ChangeProviderIdToInt_fresh_db.sql` (new file; original left untouched) that drops/recreates those indexes, restores `IX_providers_UserId` **unique** + `IX_providers_City_BusinessType` (the old script silently dropped both), transcribes the migration's two `CreateTable`s (`JsonDocs`, `provider_prescriptions`), and stamps `__EFMigrationsHistory`. Then EF applies 5–6.
- Rejected: editing the migration `.cs` (CLAUDE.md §3 — SQL Server migrations are archived as-is in Phase 1; rewriting history for a provider we're leaving is wasted effort); squashing migrations (same reason).
- Revisit: never — Phase 1 generates a fresh Npgsql initial migration and this is moot.

**12. Phase 0.7 — Flutter app did not compile; two minimal fixes applied. `medconnect_app/lib/` found to be git-ignored — OPEN**
- Fixes (agent, minimal, convention-following; see RUNBOOK §1c): `prescription_repository.dart` logger call → existing `appLogger` singleton; `prescription_list_screen.dart` String-id → int-param mismatch → navigate to `/prescription/view/{id}` like the pharmacy list does. Rejected: adding a static `AppLogger.error` overload (touches shared code for one caller); `int.parse` hack (would 404 — ids are Mongo ObjectIds).
- ✅ **RESOLVED 2026-08-17** (human-approved): root `.gitignore:15` (`lib/`), `:35/154` (`images/`), `:46` (`*.json`), `:102` (`[Dd]ebug/`) were excluding the Flutter source, brand assets, `web/manifest.json`, macOS `AppIcon` `Contents.json`, `android/app/src/debug/`, `MedConnect.API/Properties/launchSettings.json` and `appsettings.Development.json`. Fixed with directory+contents negations appended after the offending rules. Commits: `3f8cfcc` (.gitignore fix), `3ae38a0` (Flutter source snapshot — 101 files / 95 .dart, excluding the two fixed files), `579f56f` (the two compile fixes). `flutter build web --release` verified from the tracked tree. **Deliberately still ignored**: `MedConnect.API/appsettings.json` (holds burned secrets — it has *never* been in git; a secret-free version must be authored and committed in the API config chunk), `cors-config.json`, `*-sa-key.json`, `key.properties`/keystore. Un-ignored but not yet committed (belong to later chunks): `launchSettings.json`, `appsettings.Development.json`, `claudemedanalysissample/**/flutter/lib/`, `docs/legacy-specs/**/flutter/lib/`.
- Verification method: Python Playwright + headed Chrome (in-app browser pane cannot render Flutter; Chrome extension not connected). Script in session scratchpad; not added to repo.

**13. Baseline commit sequence (Prompt 0.5, amended) — done 2026-08-17; branch `restart/railway-postgres` created**
- 14 commits on `main` (`3f8cfcc`…`49fd656`), then `restart/railway-postgres` branched from `49fd656`; all further migration work happens on the branch. Sequence: .gitignore fix → Flutter source → web-build fixes → static/ relocation → 4 API chunks (auth / CORS+app.yaml handlers / JSON converters / GCS folders) → **secret-free API config** (`10e3881`: `appsettings.json` had never been tracked; sanitized copy committed, real values in user-secrets; `Jwt:SecretKey` is a loud ≥32-char placeholder so a fresh clone boots — MUST be overridden by `Jwt__SecretKey` before any deploy) → deployment configs → restart kit → Phase 0 local-dev artifacts → legacy specs/samples (sample `appsettings.json` files left ignored: one holds the burned Claude key) → ignore rules for generated junk.
- `app.yaml` committed with the handlers-only diff (no new secrets); it is sanitized when it moves to `deploy/gcp/` (Phase 4.1).
- Deferred, own reviewed step: `git rm --cached` the ~10 already-tracked debug JS/HTML files + `analyze_output.txt` + `MedConnect.API/main_url_check.js` (now matched by the new ignore rules but still in the index).
- Push to `origin` was blocked for the agent by the permission classifier — human pushes `main` and the branch.

**14. Phase 0.8 — Claude model catalog updated to 4.5/4.6/4.8, read from config with hardcoded fallback (2026-08-17)**
- Tiers: Haiku = `claude-haiku-4-5`, Sonnet = `claude-sonnet-4-6`, Opus = `claude-opus-4-8`; MaxTokens 8192 per tier (conservative for cost). `AiModelConfigService` now takes `IConfiguration` and reads `Claude:Models:{Haiku|Sonnet|Opus}:{Name|MaxTokens|Description}` (and `VertexAI:FlashModel/ProModel`) with the above as fallback; `appsettings.json` `Claude:Model/DiagnosisModel/Models:*` updated to match. Usage-monitor pricing table gained the three current tiers ($1/$5, $3/$15, $5/$25 per MTok; retired rows kept so old usage still prices).
- Repo grep for stale literals (excluding `docs/legacy-specs`, samples): constructor fallbacks in `ClaudeAiService`, `AiDiagnosisService`, `ClaudeDiagnosisService` (`claude-3-5-sonnet-20241022`, retired), `MedicineAnalysisService`/`HealthAnalysisService` (`claude-opus-4-20250514`, retired June 2026) → current tier IDs; `DiagnosisSession` doc comment; `DoctorPrescriptionService` refinement-history label was hardcoded `"claude-opus-4"` while the refinement actually runs on Gemini → now records the real `model` variable.
- **Wiring fix found on the way**: `MedicineInfoService` selected a tier via the catalog but `IClaudeAiService.ChatWithContextAsync` always sent `Claude:Model` — the tier only affected `max_tokens`. Added optional `model` parameter (default = configured `Claude:Model`, so other callers unchanged) and pass `modelConfig.Name`; the enhanced-medicine cache save now records the real provider/model instead of a hardcoded `"Claude-Sonnet-4"/"claude-sonnet-4-20250514"`.
- Verification with the NEW key: `GET /v1/models` → auth OK, 10 models visible: `claude-opus-5`, `claude-sonnet-5`, `claude-fable-5`, `claude-opus-4-8`, `claude-opus-4-7`, `claude-sonnet-4-6`, `claude-opus-4-6`, `claude-opus-4-5-20251101`, `claude-haiku-4-5-20251001`, `claude-sonnet-4-5-20250929`. `claude-sonnet-4-6` and `claude-opus-4-8` present as-is; Haiku listed under its dated ID (`claude-haiku-4-5` is the Messages-API alias). **Live 10-token Haiku call blocked**: `invalid_request_error: credit balance too low` — the new key's org has no credits. Re-run once credits are added (`RUNBOOK` §4 gate item). `/api/AiModels/available` could not be smoke-tested because `AiModelsController` injects `IMedicineInfoService`, whose Mongo cache repository creates an index in its constructor and hangs while Atlas is unreachable — the 0.5 Mongo item, not a catalog problem.
- Left alone on purpose: `AiModelsController` tier aliases (`"claude-haiku"` etc.), `ClaudeUsageMonitorService` retired pricing rows, `docs/legacy-specs/**`.

**15. Phase 0.9 — feature audit complete → `docs/FEATURE_AUDIT.md` is the Phase 5 backlog source of truth (2026-08-17)**
- Findings that change plans: the ad/revenue tier and the Flutter "v2 shell" (guest mode, nearby providers, role-select registration, bottom-nav shells, appointments, documents, profile, push) were never built; backend `MedicineController`/`HealthAnalysisController` have no Flutter caller; enhanced-medicine `combinations`/`formulary` and CDSS treatment-protocol/admission-triage are the unported halves. `MedicineController`+`MedicineAnalysisService` are the only sample→prod 1:1 match.
- Corpus hygiene: four copies of the same `Suhamai-v2-Complete` tree (`docs/legacy-specs/{AdRevenueModel,Clinical Decision Support System,.}/`, `Suhamai-v2-Implementation/`, root `claudemedanalysissample/`); ~45 unique artifacts. Deletion of duplicates/NOISE and root-doc consolidation (FEATURE_AUDIT §4) is deferred to a housekeeping task per CLAUDE.md §3 — nothing removed now.
- Secrets in tracked docs/samples (all already-burned): listed in FEATURE_AUDIT §2; add to the Phase 5 rotation sprint's scrub list. No new exposure — the burned Claude key was in `claudemedanalysissample/Program.cs` since Jan 2026.
- Two docs to *correct* rather than archive: `MedConnect.API/README.md` (marks Auth/Consultations TODO), `medconnect_app/README.md` (claims delivery/maps/WebSocket).

**MIGRATION_PLAN scope corrections applied same day** (from Phase 0.1 findings): 0.8 reworded (code change in `AiModelConfigService`), 1.2 (`Database:Provider` never read → implement), 1.4b new (`IDbConnectionFactory` for the 4 Dapper repos), 4.4 (remove/flag-gate the `IsProduction()` Cloud-SQL-Proxy connection-string rewrite; Railway runs as Production).

**16. Phase 1 — PostgreSQL is the default provider; SQL Server preserved behind the flag (2026-08-21)**
- `Database:Provider` now actually read (Program.cs + `DesignTimeDbContextFactory`); committed default flipped `SqlServer` → `Postgres`. Local container `medconnect-postgres` (postgis/postgis:16-3.4) on host port **55432** — a native Windows Postgres service owns 5432 on this machine and silently answered first (28P01); same odd-port convention as SQL Server/51433.
- Image must be PostGIS-enabled: the EF model maps 7 `geography` columns; `MedConnectDbContext` declares the `postgis` extension and switches the 2 JSON-string columns nvarchar(max)→text by provider. Single fresh `InitialPostgres` migration (20 tables); the 6 SqlServer migrations + T-SQL seeder live in `Migrations_SqlServer_Archive/` (csproj Compile Remove).
- Dapper: biggest hazard was unquoted PascalCase identifiers (PG folds to lowercase → every query fails). All identifiers now double-quoted (works on SQL Server too, QUOTED_IDENTIFIER ON); time/bool literals became parameters; geography + identity-return fragments branch via `SqlDialect`; all 4 repos route through `IDbConnectionFactory`. Full table in `docs/DAPPER_AUDIT.md`.
- Seeder: provider-neutral EF+BCrypt, seeds all 5 CLAUDE.md §5 roles (old T-SQL one only did Doctor+Pharmacy; Admin/Lab/Patient had been hand-registered).
- Verified on Postgres: 5 role logins, doctor profile, consultations, AiModels/available (Mongo), Dapper provider get-by-user/get-by-id/nearby with a real geography round-trip (register with lat/lng → approve → found at ~1.2 km), and `INSERT … RETURNING "Id"` shape. Watch item: no GIST index on `providers."Location"` yet (DAPPER_AUDIT residual risks).
- Gotchas for posterity: `dotnet ef database update --no-build` right after `migrations add` silently applies nothing (migration not compiled yet — build first); Npgsql timestamptz requires `DateTime` params with Kind=Utc (all repo params are UtcNow-derived).

**17. Phase 2 — Gemini via API key by default; Gemini 3 series models (2026-08-21)**
- `GeminiApiClient` is the single transport for every generateContent call; `Gemini:Mode` = `ApiKey` (default, generativelanguage.googleapis.com, `x-goog-api-key` header) | `VertexAi` (regional aiplatform + ADC, kept compiled for the road back to GCP). The three Gemini services and the refinement/scan call sites kept their request bodies, retries and parsers — only endpoint/auth moved.
- **Models (user decision: 3 series, not 2.x)**: Flash/OCR = `gemini-3.7-flash` (newest stable Flash as of Aug 2026); Pro/refinement = `gemini-3.1-pro-preview` — Google has no stable 3-series Pro yet (`gemini-2.5-pro` is still the stable Pro); revisit the config when one ships. All names flow from `VertexAI:FlashModel/ProModel` (historical section name, both modes read it); code fallbacks are `GeminiApiClient.DefaultFlashModel/DefaultProModel`.
- Stale-label cleanup: `gemini-1.5-pro` defaults in ConsultationService/DiagnosisService/MongoModels and every hardcoded `gemini-2.5-*` in OcrRefinementController, DoctorPrescriptionService, PrescriptionScanService now use the configured names, so Mongo docs record the model actually used.
- Verified without a key: build, boot, `/api/AiModels/available` → GeminiFlash `gemini-3.7-flash`, GeminiPro `gemini-3.1-pro-preview`; client logs `mode=ApiKey`. Missing key produces a clear config error at call time, not startup. **2.5 live OCR test pending a free key** (aistudio.google.com/apikey → user-secrets `Gemini:ApiKey`).

**18. Phase 3 — file storage behind `IFileStorage`; Local is the default provider (2026-08-25)**
- `Storage:Provider` = `Local` (default) | `GCS` | `R2` (stub). No public-bucket assumption anywhere: viewable URLs are `/api/images/file/{path}` proxy URLs (prefixed with `Storage:PublicBaseUrl`, default `http://localhost:5000` — Railway sets its domain), except GCS mode which keeps returning signed URLs exactly as before.
- Compatibility contract: every `IFileStorage` read/delete accepts an object path, a proxy URL, **or** a historical `storage.googleapis.com` URL (`FileStorageDefaults.NormalizeToObjectPath`) — DB/Mongo records written before the migration keep resolving on either provider.
- `ICloudStorageService`/`CloudStorageService` removed as a refactor-move: the GCS logic lives on verbatim in `Services/Storage/GcsStorage.cs` (upload ACL fallback, UrlSigner paths), per the "refactor, don't delete" intent; git history retains the original file. The `StorageClient` DI factory (with its `null!` fallback) is now only resolved when `Storage:Provider=GCS`, so off-GCP startups no longer attempt ADC for storage.
- `LocalDiskStorage`: `Storage:LocalPath` (default `./data/uploads`, created on boot, git-ignored), `{folder}/{guid}{ext}` naming preserved, folder sanitizer + full-path escape guard (encoded-traversal probe returns 404).
- Smoke-tested end-to-end on Local minus the billing-blocked OCR leg: upload via `POST /api/ocr/prescription` → bytes on disk → proxy GET returns sha256-identical image/jpeg; legacy `/api/images/prescription/{id}` routes now ride the same proxy.
- Watch items: URLs stored in records bake in `PublicBaseUrl` (same trade-off as the old absolute GCS URLs — revisit if the domain ever changes post-Railway); R2 needs AWSSDK.S3 when implemented; Flutter render check deferred to the Phase 4 smoke test alongside live OCR.

**19. Phase 4.1/4.4 — GCP artifacts archived to deploy/gcp; App Engine code paths gated off (2026-08-25)**
- 10 GCP files + Android script moved via `git mv` (history preserved) into `deploy/gcp/` and `deploy/android/`; `deploy/gcp/README.md` documents each file and the config-only return path (copy app.yaml back or `--appyaml=`, flip `Database__Provider`+`Database__UseCloudSqlSocket` / `Gemini__Mode=VertexAi` / `Storage__Provider=GCS`, add origins).
- **app.yaml sanitized**: it was tracked with real `Database__Password` (`Talipot@123`), the full Mongo Atlas URI (same password) and the production `Jwt__SecretKey`. All three were ALREADY on the burned list (#13); pre-sanitization values remain in git history — rotation before public launch stays mandatory, and none of them may ever be reused.
- CORS: standard `UseCors("MobileApp")` reading `CORS:AllowedOrigins` replaces the App Engine Origin-stripping workaround (archived verbatim in `deploy/gcp/notes.md`). Behavior change accepted: unknown origins now get NO `Access-Control-Allow-Origin` (the workaround reflected a default for everything); deployed origins are appended via `CORS__AllowedOrigins__N` env vars (N continues after the 7 committed dev origins).
- Cloud-SQL-Proxy rewrite gated behind `Database:UseCloudSqlSocket=true` (default false) inside the SqlServer branch — Railway runs as Production and previously would have silently replaced the connection string with `Server=localhost,1433`.
- Storage URLs (closes #18 watch item): `LocalDiskStorage` now emits **relative** `/api/images/file/{path}` (no `Storage:PublicBaseUrl`, key removed) so records survive domain changes; old absolute URLs keep resolving via the normalizer. Flutter: new `ApiConstants.resolveMediaUrl` (+`apiOrigin`), applied at the two direct-render screens (lab_result_detail, prescription_detail); consultation_detail's proxy helper lost its hardcoded App Engine host. The filename-based proxy helpers (doctor/scanned prescription views) needed no change; the 5 other `Image.network` sites render local file previews, untouched.
- Verified under `ASPNETCORE_ENVIRONMENT=Production` locally (config via env vars, as Railway will): Postgres boot with no rewrite, Doctor login, OPTIONS preflight 204 + ACAO for `http://localhost:3000`, no ACAO for unknown origins, proxy 200 for the Phase-3 file, fresh upload stored + served through a relative proxy URL.

**20. Phase 4.2/4.3 — Railway image + PostGIS-as-custom-service; startup migrate/seed flags (2026-08-25)**
- **Database on Railway = custom service from `postgis/postgis:16-3.4`**, not the stock Postgres template. Reason: the schema needs `CREATE EXTENSION postgis` and the stock template runs plain `postgres` where the PostGIS packages simply aren't installed (missing extension files, not a permissions problem). The custom image is the exact tag compose uses locally → schema parity; the migration's `CREATE EXTENSION IF NOT EXISTS` runs as the `POSTGRES_USER` bootstrap superuser (verified in the local container rehearsal, which applied the identical migration that way).
- Railway Dockerfile facts worth remembering: aspnet:8.0 already ships a non-root `app` user (uid 1654) — adding one fails (exit 9); curl must be installed for HEALTHCHECK; `PORT` is expanded in the entrypoint shell (`--urls http://0.0.0.0:${PORT:-8080}`).
- `MIGRATE_ON_STARTUP` (bool env, default false) runs `Database.Migrate()` at boot — chosen over release-phase commands for a single instance; workstation `dotnet ef database update` documented as the alternative. `SEED_TEST_USERS` (default false; Development still always seeds) gates the 5-user seeder — set true for the first deploy, off once real accounts exist.
- Serilog on Railway: file sink redirected to the volume via `Serilog__WriteTo__1__Args__path=/data/logs/...` (or disabled — README shows both); one volume at `/data` carries uploads + logs.
- Local rehearsal caught a test-harness trap, not an app bug: Git Bash MSYS path conversion rewrote `-e Storage__LocalPath=/data/uploads` into `D:/Program Files/Git/data/uploads` — pass Docker env vars from PowerShell (or MSYS_NO_PATHCONV=1) when values look like absolute POSIX paths.
- 4.5 remaining: the dashboard actions themselves (create services, paste variables, attach volumes) — human step, choreographed in deploy/railway/README.md steps 1–6.

**21. 2026-11-27 — Mediscribe React app becomes the suhamai.com front end on this API; Flutter narrows to a pharmacy scanner on probation; port starts after Phase 4.**
- Why: one back end (this .NET API) for web, the Flutter scanner and future clients; the Mediscribe React app already covers the patient/doctor web experience the Flutter app was never finished for (see #15 / FEATURE_AUDIT).
- Consequences: no new patient/doctor screens in Flutter (CLAUDE.md §8); API-side scope and rules in `docs/MEDISCRIBE_PORT.md`; existing Flutter-used endpoints must not break while `/api/v1/assist`, `/directory`, `/lens` are added; production DB scripts go under `DBScripts/<year>/<MMM-YY>/`.
- Sequencing: no Mediscribe work until Phase 4 (Railway) is green. A medical-store pilot (~mid-Dec 2026) needs the Railway API + Flutter on an Android phone first.
- Revisit when: the Flutter scanner's probation is reviewed after the pharmacy pilot.

**22. Phase 4.5 — API live on Railway via `railway up`; volume ownership via entrypoint privilege drop (2026-11-29)**
- **Account**: the Talipot Railway account's trial had expired; deployed on the user's personal Railway account (trial: one-time $5, 30 days, ~1 GB RAM/service, 500 MB volumes; services STOP when it ends). Fine for setup/testing; **upgrade to Hobby before the pilot** (same project/URL survive). Projects can be transferred to a Talipot workspace later.
- **Source = `railway up` from `MedConnect.API/`, not GitHub** (user decision): the TalipotTech repo would need the Railway GitHub app approved on the org. Consequence: deploys ship the local working tree — commit before deploying. GitHub autodeploy (Root Directory `MedConnect.API`) can replace it later with no config change.
- **Volume ownership**: Railway mounts volumes root-owned, hiding the image's app-owned `/data/*` → first upload failed (`UnauthorizedAccessException '/data/uploads'`). Chosen: `RAILWAY_RUN_UID=0` + entrypoint that chowns `/data`, `/data/uploads`, `/data/logs` (non-recursive) then `exec setpriv --reuid=app` into dotnet — the API process stays uid 1654. Rejected: running the API as root (the README's earlier fallback) and a recursive chown on every boot (slow as uploads grow; app-created files are already app-owned).
- **No `railway.json`**: CLI 5.77 warns Config-as-Code is deprecated ("existing files keep working until 2026-12-01") in favour of `.railway/railway.ts` IaC, which takes ownership of project config incl. variables. Not adopting a new ownership model two weeks before a pilot; healthcheck path is a dashboard service setting instead (replicas=1 and restart-on-failure are defaults). Revisit after the pilot.
- **Swagger**: was Development-only, and swagger.json had been 500ing in every environment (UI page loaded, document didn't): Swashbuckle 6.8 rejects `[FromForm]` on a single `IFormFile` (dropped — IFormFile binds from the form by name anyway; multipart still advertised) and duplicate DTO names (`PatientInfoDto` in DTOs + Services) collided on schema id (namespace-qualified ids now). New flag `Swagger:Enabled` (default false); pilot sets `Swagger__Enabled=true`. Turn off before public launch — it advertises the known-unauthenticated endpoints.
- **Credential hygiene**: a git-ignored GCP SA key (`MedConnect.API/medconnect-sa-key.json`) would have been baked into any image built from that folder (`COPY . ./`); `.dockerignore` + new `.railwayignore` now exclude SA keys, `.env*`, pem/pfx. Also: **the GitHub repo is PUBLIC**. The burned secrets (#13/#19) were already public on `origin/main` before this session's push — rotation is "now" for anything still valid, not "before launch".
- **Verified on https://api-production-042a5e68.up.railway.app**: /health, swagger json (105 paths) + UI, 5 role logins, upload stored to `/data/uploads`, proxy returns sha256-identical bytes; after restarting postgres ("directory appears to contain a database; Skipping initialization") and api, logins + the same file still served. Open: Mongo Atlas URI (4.5b), Gemini/Claude billing (OCR/AI legs).

**23. Phase 4.5b — Atlas access for Railway: dedicated least-privilege DB user (2026-12-05)**
- Atlas project `5a7f1392df9db128c1151ca4`, `Cluster0` (`cluster0.7xsrhaq.mongodb.net`). New DB user **`medconnect-railway`, role `readWrite@medconnect` only** (not the pre-existing `Admin` user, which holds `readWriteAnyDatabase@admin` — left untouched; if that is the burned pre-restart credential (#13), delete or rotate it in the rotation sprint). Password: 24 random bytes hex (no URL-encoding needed), generated in the same PowerShell pipeline that created the user and set `ConnectionStrings__MongoDB` via `--set-from-stdin` — it exists only in Atlas and Railway.
- Network: the access list already contained `0.0.0.0/0` (plus the auto-setup home IP) — required because Railway Hobby/trial has no static egress; the per-DB, per-user credential is the real control.
- Trap hit: `atlas clusters connectionStrings describe` returns only `mongodb+srv://<host>` — **no credentials**. Set that alone and the driver connects unauthenticated; Atlas answers `user is not allowed to do action [createIndex] on [medconnect.*]` (reads like a role problem, is an auth problem). Always build `mongodb+srv://<user>:<pw>@<host>/?retryWrites=true&w=majority`. Database name in the URI is irrelevant: `Program.cs` uses `GetDatabase("medconnect")`.
