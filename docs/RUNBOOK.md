# RUNBOOK.md — MedConnect / Suham.AI

> Phase 0.1 inventory (written 2026-08-17, read-only pass — no code changed). Describes how the code
> **actually** runs today (SQL Server + Vertex AI + GCP assumptions), and what must change per phase.
> Update this file whenever commands change (see `AGENTS.md`).

Companion docs: `CLAUDE.md` (rules), `docs/MIGRATION_PLAN.md` (phase checklist), `docs/DECISIONS.md` (why),
`PROJECT_STATUS.md` (full status/handoff), `.github/copilot-instructions.md` (pre-restart architecture detail).

---

## 0. Repo state at time of writing (§4 of the task)

| Item | Value |
|---|---|
| Branch | `restart/railway-postgres` (created 2026-08-17 from `main` @ `49fd656`; all migration work lives here) |
| HEAD at inventory time | `36927fa` — *Add doctor prescription workflow and role-based dashboards* — 2026-01-13 10:05 +0530 |
| Baseline after Prompt 0.5 | `main` = `49fd656` — 14 commits `3f8cfcc`…`49fd656` (see DECISIONS #13); working tree **clean** |
| Working tree (historical, at inventory) | was dirty — 5 tracked API files modified, ~30 deleted under `static/web/`, ~19 untracked at `static/`, plus untracked docs/config — all now committed (below is kept for the record) |
| Phase 4.1 note (2026-08-25) | GCP deploy artifacts no longer at root/`MedConnect.API/` — all under `deploy/gcp/` (`deploy/gcp/README.md` = how to go back; `notes.md` = removed App Engine CORS middleware + Cloud SQL rewrite). `Database:UseCloudSqlSocket` gates the old Production rewrite (default false). Local storage URLs are now relative `/api/images/file/...` |
| Toolchain found on this machine | .NET SDK 8.0.424 (also 9/10) + ASP.NET runtime 8.0.30 ✅ · Flutter 3.38.5 / Dart 3.10.4 ✅ · Docker 29.2.1 ✅ · gcloud 539 ✅ · `cloud-sql-proxy.exe` present at repo root (useless now — see §3) |

### `git diff --stat` (tracked files, all under MedConnect.API — the Jan 18–21 2026 work)

```
MedConnect.API/Controllers/AuthController.cs       | 114 +++++-
MedConnect.API/DTOs/EnhancedMedicineDTOs.cs        | 440 +++++++++++++++++++++
MedConnect.API/Program.cs                          | 134 +++++--
.../Services/Doctor/DoctorPrescriptionService.cs   |   8 +-
MedConnect.API/app.yaml                            |   6 +
5 files changed, 642 insertions(+), 60 deletions(-)
```

| File | What changed (uncommitted) |
|---|---|
| `Controllers/AuthController.cs` | Refresh tokens are now signed JWTs (`tokenType: "refresh"` claim) instead of opaque random bytes; `/api/auth/refresh` now **validates** signature/lifetime (previously only parsed); access token gains `DoctorId`/`PatientId`/`PharmacyId`/`LabId` claims; `GET /profile` returns an anonymous object with `ProfileDetails`. Still stateless (no store/rotation), `tokenType` not checked on refresh. |
| `Program.cs` | Built-in `UseCors("MobileApp")` commented out ("App Engine Flex strips Origin"); replaced with hand-rolled `ResolveAllowedOrigin`/`ApplyCorsHeaders` middleware + catch-all `OPTIONS` route (defaults to `https://app.suhamai.com` when Origin missing; always sends `Allow-Credentials: true`). **Phase 4.4 archives this into `deploy/gcp/notes.md` and restores standard `UseCors`.** |
| `DTOs/EnhancedMedicineDTOs.cs` | +6 `Flexible*Converter` JSON converters (Pregnancy/Lactation/Pediatric/Geriatric/Storage/Overdose) — tolerate Claude returning a string where an object is expected. Additive; **keep** (CLAUDE.md §6). |
| `Services/Doctor/DoctorPrescriptionService.cs` | GCS folders `doctor-prescriptions`/`doctor-refinements` → `prescriptions` for consistency. |
| `app.yaml` | `handlers: [{url: /.*, script: auto, secure: always}]` so OPTIONS reaches the app. |

### Untracked (`??`)

- Restart docs/config (new, Aug 2026): `CLAUDE.md`, `AGENTS.md`, `.env.example`, `docs/`, `prompts/`, `PROJECT_STATUS.md`
- Pre-restart leftovers (Jan 2026): `.github/copilot-instructions.md`, `dispatch.yaml`, `MedConnect.API/.gcloudignore`, `MedConnect.API/nginx.conf`, `MedConnect.API/iam-policy.yaml` → all destined for `deploy/gcp/` in Phase 4.1
- `medconnect_app/static/**` (19 files, top-level layout) — the corrected App Engine deploy root; the tracked `static/web/**` (30 files) is the stale nested copy and shows as deleted. Committing as-is is correct. Becomes irrelevant once Flutter web moves to Vercel/Netlify (Phase 4.6).
- `repopack-output.txt` — generated dump, should be git-ignored.

---

## 1. Build & run locally — exact current steps

### 1a. What the code assumes today (pre-Phase-0 reality)

- **SQL Server** at `127.0.0.1,51433` (from `ConnectionStrings:SqlServer` in `appsettings.json`) — historically the Cloud SQL Proxy listening on 51433. **Cloud SQL instance is gone** (billing). Nothing listens there on a fresh machine.
- **MongoDB Atlas** cluster `m0.is272vl.mongodb.net` via the committed URI — burned credentials; may or may not still resolve. Mongo failure does **not** stop startup (client is lazy) but every prescription-scan/medicine/diagnosis-doc feature fails.
- **Vertex AI + GCS** via Application Default Credentials (`gcloud auth application-default login`) — no ADC → GCS client is created as `null!` (warning only) and OCR/Gemini calls throw at first use.
- Development-mode startup calls `DatabaseSeeder.SeedAsync()` (raw **T-SQL** — `IF NOT EXISTS`, `[brackets]`, `GETUTCDATE()`) which seeds only the **Doctor** and **Pharmacy** users + sample patients/pharmacy. Admin/Lab were registered manually via `POST /api/auth/register` (`register-users.ps1`, though that script uses different phone numbers than the CLAUDE.md table). There is **no `Database.Migrate()` on startup** — schema must be created with `dotnet ef database update` first, or the seeder logs a warning and the API starts with an empty/absent schema.

### 1b. API — steps that work once Phase 0.2–0.5 land

> **⚡ Phase 1 (2026-08-21): PostgreSQL is now the DEFAULT provider.** The steps below are the
> Phase-0 SQL Server procedure, kept for the `Database:Provider=SqlServer` fallback path.
> Current happy path: `docker compose -f docker-compose.local.yml up -d postgres` (PostGIS image,
> host port **55432** — native 5432 clash, DECISIONS #16), user-secrets `ConnectionStrings:Postgres`
> (+ optional `Database:Provider=Postgres`, now also the committed default), `dotnet ef database update`
> (single `InitialPostgres` migration — **build first**, `--no-build` right after `migrations add`
> silently applies nothing), `dotnet run`. The EF seeder now creates **all 5** test users itself —
> no manual registration, no migration-4 hand-apply, no T-SQL seeder (both archived in
> `Migrations_SqlServer_Archive/`). Dapper portability notes: `docs/DAPPER_AUDIT.md`.

```powershell
# 0. Prereqs (present on this machine): .NET 8 SDK, Docker Desktop, dotnet-ef tool
dotnet tool install --global dotnet-ef --version 8.*      # once

# 1. Local SQL Server 2022 container  (Phase 0.2 ✅ — docker-compose.local.yml, host port 51433)
Copy-Item .env.example .env        # then set SQLSERVER_SA_PASSWORD (Docker Desktop must be running)
docker compose -f docker-compose.local.yml up -d db
docker inspect --format '{{.State.Health.Status}}' medconnect-sqlserver   # wait for "healthy" (~75 s first start)

# 2. Point the API at it WITHOUT editing appsettings.json  (Phase 0.3 ✅ — done on this machine)
cd MedConnect.API
dotnet user-secrets init           # done: csproj now has <UserSecretsId>; store lives in %APPDATA%\Microsoft\UserSecrets\<id>\secrets.json
# Same options as the committed string — ONLY credentials/host differ:
dotnet user-secrets set "ConnectionStrings:SqlServer" "Server=127.0.0.1,51433;Database=medconnect;User Id=sa;Password=<SQLSERVER_SA_PASSWORD from .env>;TrustServerCertificate=true;Encrypt=true;Connect Timeout=60;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;"
dotnet user-secrets list           # verify (Development env only — user-secrets are ignored in Production)
# If you rotate SQLSERVER_SA_PASSWORD in .env: `docker compose -f docker-compose.local.yml down -v && up -d db` (SQL Server bakes the sa password at first init) and re-run the `set` above.
dotnet user-secrets set "Claude:ApiKey" "<NEW key>"                       # Phase 0.5
dotnet user-secrets set "ConnectionStrings:MongoDB" "mongodb://localhost:27017/medconnect"   # local container (done 2026-08-18); Atlas URI only for Railway
dotnet user-secrets set "Jwt:SecretKey" "<openssl rand -base64 48>"

# 3. Schema + seed  (Phase 0.4 ✅ — done on this machine 2026-08-17)
# ⚠️ `dotnet ef database update` CANNOT run straight through: migration 4 (20251225110840_ChangeProviderIdToInt)
#    converts uniqueidentifier keys → int IDENTITY via AlterColumn, which SQL Server rejects
#    ("To change the IDENTITY property of a column, the column needs to be dropped and recreated");
#    `dotnet ef migrations script` throws on it too. It was always applied by hand (database/ChangeProviderIdToInt.sql).
#    Fresh-DB procedure (destructive for provider tables — fine, DB is empty):
dotnet build
dotnet ef database update 20251225061603_MakePrescriptionFieldsNullable --no-build       # migrations 1–3
cd ..
MSYS_NO_PATHCONV=1 docker exec -i medconnect-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<SQLSERVER_SA_PASSWORD>" -C -b < database/ChangeProviderIdToInt_fresh_db.sql
#    ^ replaces migration 4 (drops dependent indexes first, recreates providers/links/refs with int ids,
#      creates JsonDocs + provider_prescriptions, stamps __EFMigrationsHistory)
cd MedConnect.API
dotnet ef database update --no-build                                                    # migrations 5–6
dotnet ef migrations list --no-build                                                    # nothing "(Pending)"

dotnet run                         # Development env → T-SQL seeder runs AS-IS (Doctor 9876543210 + Pharmacy 9876543212 + sample patients/pharmacy)
# then register the other 3 via POST http://localhost:5000/api/auth/register (Swagger or curl):
#   {"phone":"+919900000001","password":"AdminTest@123","role":"Admin","fullName":"System Admin","email":"admin@medconnect.test"}
#   {"phone":"+918800000001","password":"LabTest@123","role":"Lab","fullName":"Lab Technician","email":"lab@medconnect.test"}
#   {"phone":"9876543211","password":"Patient@123","role":"Patient","fullName":"Amit Sharma","email":"patient@medconnect.test"}
# (Phase 1.5b replaces all of this with an idempotent 5-role C# seeder.)

# 4. Verify  (Phase 0.6 ✅ on this machine)
#   http://localhost:5000/health   → 200 "Healthy"
#   http://localhost:5000/swagger  → loads (Development only)
#   POST /api/auth/login for all 5 roles → 200 with matching "role" (verified 2026-08-17)
```

`launchSettings.json` profile `http` → `http://localhost:5000`, `ASPNETCORE_ENVIRONMENT=Development`. Logs to console + `logs/medconnect-<date>.log`.

**State on this machine after 0.4 (2026-08-17)**: container up, schema at migration 6, seeder ran, 5 users exist, `/health` Healthy, all 5 logins return 200. Gotcha hit on the way: a stale `MedConnect.API.exe` from Aug 15 was still holding port 5000 and locking `bin/` — if `dotnet build` fails with MSB3027 "file is locked by MedConnect.API (pid)", stop that process first.

### 1c. Flutter web  (Phase 0.7 ✅ 2026-08-17)

> ✅ **(Resolved 2026-08-17)** `medconnect_app/lib/` (95 Dart files) and `assets/images/` had NEVER been in git — root `.gitignore`
> Python/VS template rules (`lib/`, `images/`, `*.json`, `[Dd]ebug/`) excluded them. Fixed in `3f8cfcc`, source committed in `3ae38a0`,
> compile fixes in `579f56f` (DECISIONS #12). Note `MedConnect.API/appsettings.json` is *also* untracked (`*.json`) and stays that
> way until a secret-free version exists — today the API's committed config is only `app.yaml`.

```powershell
cd medconnect_app
flutter pub get
flutter analyze --no-fatal-infos     # 245 warnings/infos, 0 errors after the two 0.7 fixes below
flutter run -d chrome                # debug build → base URL http://127.0.0.1:5000/api
#   or headless-friendly:  flutter run -d web-server --web-port 3000 --web-hostname localhost
```

**Compile state found on 2026-08-17: the app did NOT compile** (`flutter build web` → 3 errors). Two minimal fixes applied so 0.7 could run (there is no git history for `lib/`, so "when did this break" is unanswerable):
- `lib/data/repositories/prescription_repository.dart` — called a non-existent static `AppLogger.error(..., error:, stackTrace:, context:)`; now imports `core/services/app_logger.dart` and calls the singleton `appLogger.error(msg, e, stackTrace)`.
- `lib/presentation/screens/prescription_list_screen.dart:118` — passed `PrescriptionSummary.id` (String, Mongo ObjectId) to `PrescriptionDetailScreen(prescriptionId: int)`; now navigates to `/prescription/view/{id}` (`ScannedPrescriptionViewScreen`) exactly like `pharmacy_prescription_list_screen.dart` does. `prescription_detail_screen.dart` import removed from that file.

**Walkthrough result** (Playwright script `walkthrough.py`, headed Chrome, fresh browser context per role, semantics enabled via `flt-semantics-placeholder`):

| Role | Login method | Landed on | Console errors |
|---|---|---|---|
| Doctor | Quick Login button | `#/doctor-dashboard` | 0 |
| Pharmacy | Quick Login button | `#/pharmacy-dashboard` | 0 |
| Admin | Quick Login button | `#/dashboard` | 0 |
| Lab | Quick Login button | `#/lab-dashboard` | 0 |
| Patient | typed phone/password (no Quick button) | `#/patient-dashboard` | 0 |

Note: the in-app Browser pane cannot render Flutter (hidden pane → no frames → Flutter never paints); use a real/headed Chrome. Router uses hash URLs (`/#/…`).

- Base URL logic: `lib/core/constants/api_constants.dart:8-16` — `kIsWeb && kReleaseMode` → appspot URL, else `http://127.0.0.1:5000/api`. **No env/`--dart-define` mechanism** — Phase 4.6 fixes this. No Android-emulator (`10.0.2.2`) branch.
- Login screen has a **Quick Login (Testing)** panel with all 5 role credentials (`lib/presentation/screens/login_screen.dart:466-521`).
- Role redirect: `lib/config/router.dart:44-85` (admin→`/dashboard`, doctor→`/doctor-dashboard`, pharmacy→`/pharmacy-dashboard`, lab→`/lab-dashboard`, patient→`/patient-dashboard`).
- Web release builds register **two** service workers (`web/sw.js` custom + Flutter's own) — irrelevant for `flutter run -d chrome` debug; revisit in Phase 4.6.
- Codegen (only if models change): `flutter pub run build_runner build --delete-conflicting-outputs`.

### 1e. Phase 0.5 — the two inputs still needed (Claude credits, MongoDB URI)

**Claude**: the key is set (`dotnet user-secrets list` → `Claude:ApiKey`, 108 chars) and authenticates, but the Anthropic org behind it has **no prepaid credits**. Add some at https://console.anthropic.com → *Plans & Billing* → *Buy credits* ($5 is plenty for Phase 0). Then re-run the gate:

```bash
KEY=$(cd MedConnect.API && dotnet user-secrets list | grep '^Claude:ApiKey' | sed 's/^Claude:ApiKey = //')
curl -s https://api.anthropic.com/v1/messages -H "x-api-key: $KEY" -H "anthropic-version: 2023-06-01" -H "content-type: application/json" \
  -d '{"model":"claude-haiku-4-5","max_tokens":10,"messages":[{"role":"user","content":"Reply with exactly: OK"}]}'
# expect "stop_reason":"end_turn" and a text block "OK"
```

**MongoDB — where the app reads it**: `ConnectionStrings:MongoDB` (`Program.cs:64`, singleton `IMongoClient`; database name `medconnect` is hardcoded at `Program.cs:95`). The committed `appsettings.json` carries the placeholder `mongodb://localhost:27017/medconnect`; a real value goes into **user-secrets** locally (`cd MedConnect.API && dotnet user-secrets set "ConnectionStrings:MongoDB" "<uri>"`) and into the `ConnectionStrings__MongoDB` env var on Railway later. Two ways to get a URI:

1. **Local container — zero sign-up, what this machine uses (done 2026-08-18).** A stand-alone container `medconnect-mongo` (`mongo:7`, volume `medconnect-mongo-data`, port 27017) already exists — `docker start medconnect-mongo` if it is stopped. ⚠️ A stopped **MongoDB 8.0 Windows service** also exists on this machine; leave it stopped or it will fight the container for 27017. To fold the container into compose, add to `docker-compose.local.yml`:
   ```yaml
     mongo:
       image: mongo:7
       container_name: medconnect-mongo
       ports: ["27017:27017"]
       volumes: ["medconnect-mongo-data:/data/db"]
       restart: unless-stopped
   ```
   plus `medconnect-mongo-data:` under `volumes:`, then `docker compose -f docker-compose.local.yml up -d mongo`. The committed placeholder `mongodb://localhost:27017/medconnect` then works as-is — **but** the user-secrets store currently overrides it with the burned Atlas URI, so either delete that secret (`dotnet user-secrets remove "ConnectionStrings:MongoDB"`) or set it to the local URI. `Program.cs:68` sets `SslSettings`, but the driver only uses TLS when the URI asks for it (`tls=true` / `+srv`), so a plain `mongodb://localhost` works.
2. **MongoDB Atlas free tier (M0)** — what production used and what Railway will use in Phase 4, so credentials created now can be reused. https://cloud.mongodb.com → create/open a project → *Build a Database* → **M0 Free** (region near you, e.g. Mumbai `ap-south-1`) → *Database Access*: add a database user with a **new** username/password (never the burned one) → *Network Access*: add your current IP (or `0.0.0.0/0` for dev only) → *Connect* → *Drivers* → copy `mongodb+srv://<user>:<password>@<cluster>.mongodb.net/` and append the DB name + options: `mongodb+srv://<user>:<password>@<cluster>.mongodb.net/medconnect?retryWrites=true&w=majority`. URL-encode special characters in the password (`@`→`%40`, `:`→`%3A`, `/`→`%2F`). Set via user-secrets as above.

Verify either way: `dotnet run`, then `curl http://localhost:5000/api/AiModels/available` returns within a few seconds (verified 2.7 s on 2026-08-18) and lists the three Claude tiers + two Gemini models.

### 1d. Legacy scripts (do not use for local dev any more)

`Start-SqlServerProxy.ps1` (Cloud SQL Proxy → dead instance), `Start-Flutter-App.ps1` (checks for `cloud_sql_proxy` on port 5433 — even older Postgres-era assumption), `Deploy-*.ps1`, `Force-Deploy-Web.ps1`, `setup-gcp.ps1` → all move to `deploy/gcp/` in Phase 4.1. `Start-Api.ps1` is just `dotnet run`.

---

## 2. Every place configuration / secrets are read

Sources, in .NET precedence order (last wins): `appsettings.json` → `appsettings.Development.json` (Development only; only touches log levels) → **user-secrets** (Development only; not yet initialised) → **environment variables** (`Section__Key`; in old prod supplied by `app.yaml env_variables`) → command line.
There is **no `appsettings.Production.json`**.

Legend for "Current source": **AS** = `appsettings.json` (committed, burned values) · **AY** = overridden by `MedConnect.API/app.yaml` in the old GCP prod · **HC** = hardcoded in code · **—** = declared but never read.

| Key | Where read (file:line) | Current source / value | Notes / phase |
|---|---|---|---|
| `ConnectionStrings:SqlServer` | `Program.cs:31` (EF), `Repositories/ProviderRepository.cs:35`, `Repositories/CommonRepositories.cs:26,127,259` (Dapper) | **AS** — `Server=127.0.0.1,51433;…` + password | Phase 0.3 → user-secrets; Phase 1 → `ConnectionStrings:Postgres` + `Database:Provider` switch. Note the 4 Dapper repos read the connection string **independently** of EF — all must follow the provider flag. |
| `ConnectionStrings:SqlServerProduction` | — (nowhere) | AS — dead Cloud SQL socket path | inert |
| `Database:InstanceConnectionName/DatabaseName/Username/Password` | `Program.cs:36-39` — **only when `IsProduction()`**, rebuilds conn string as `Server=localhost,1433;…` (assumes in-container Cloud SQL Proxy) | AS + **AY** | GCP-only path; Phase 4 must not run as Production without replacing this block (Railway will set `ASPNETCORE_ENVIRONMENT=Production`!). Phase 1.2 rewrites this section. |
| `Database:Provider` | — (declared `"SqlServer"`, **never read**) | AS | Phase 1.2 makes it live |
| `Database:ServiceAccount` | — | AS | inert |
| `ConnectionStrings:MongoDB` | `Program.cs:64` (singleton `IMongoClient`); DB name `"medconnect"` **HC** at `Program.cs:95` | **AS** (+ **AY**) — Atlas SRV URI with embedded creds | Phase 0.5 → user-secrets with NEW Atlas creds |
| `GCP:ProjectId` | `Services/GeminiOcrService.cs:229` (throws if missing), `GeminiMedicineService.cs:29` (throws), `GeminiDiagnosisService.cs:31`, `Program.cs:597` (log) | AS + AY = `booming-being-472504-s5` | Vertex-only; Phase 2 makes it optional behind `Gemini:Mode=VertexAi` |
| `GCP:Location` | `GeminiOcrService.cs:230`, `GeminiMedicineService.cs:30`, `GeminiDiagnosisService.cs:33`, `Program.cs:598` | AS + AY = `us-central1` (default in code `us-central1`) | Vertex-only |
| `GCP:BucketName` | `Services/CloudStorageService.cs:30` (throws if missing) | **AS only** = `medconnect-images-dev` (not overridden in prod) | Phase 3 → `Storage:Provider`/`Storage:LocalPath` |
| `GCP:UseApplicationDefaultCredentials` | `Program.cs:109` (StorageClient; `false` → `NotImplementedException`), `GeminiDiagnosisService.cs:131` | AS + AY = `true` | Vertex/GCS only |
| `GCP:ServiceAccountKeyPath` | `CloudStorageService.cs:179`, `GeminiDiagnosisService.cs:137`, `GeminiMedicineService.cs:143` | AS = `../medconnect-sa-key.json` (file exists at repo root, **0 bytes**) | Vertex/GCS only |
| `VertexAI:Model` | `GeminiOcrService.cs:231` | AS + AY = `gemini-2.5-flash` | Phase 2: `Gemini:*` reads same names |
| `VertexAI:FlashModel` | `ModelSelectionService.cs:35,49`, `GeminiDiagnosisService.cs:34` | AS = `gemini-2.5-flash` | |
| `VertexAI:ProModel` | `ModelSelectionService.cs:36` (code default **`gemini-3-pro-preview`** ≠ config `gemini-2.5-pro`) | AS = `gemini-2.5-pro` | Phase 2.4 cleanup |
| `VertexAI:Temperature` / `MaxRetries` | `GeminiOcrService.cs:232-233` | AS = 0.1 / 3 | |
| `OCRCache:ExpirationHours` | `Services/OcrCacheService.cs:27` | AS = 24 | `SlidingExpirationHours` declared, not read |
| `Jwt:SecretKey` | `Program.cs:156` (throws if missing), `Controllers/AuthController.cs:244,474,499` | **AS** (+ AY) — dev key literally says "change-in-production" | Phase 0.3 → user-secrets (new value); Railway env var |
| `Jwt:Issuer` / `Audience` | `Program.cs:155-173` (validation), `AuthController.cs:251,253,479-480,504-505` | AS = `MedConnect.API` / `MedConnect.Mobile` (+AY) | |
| `Jwt:AccessTokenExpirationMinutes` / `RefreshTokenExpirationDays` | `AuthController.cs:483,508` (defaults 30 / 7) | AS = 30 / 7 (+AY) | |
| `Claude:ApiKey` | `Services/ClaudeAiService.cs:38`, `AiDiagnosisService.cs:35`, `ClaudeDiagnosisService.cs:30`, `MedicineAnalysisService.cs:43`, `HealthAnalysisService.cs:40` (each throws if missing) | **AS only** — real `sk-ant-…` key, **never overridden in prod**, shipped in the image | Phase 0.5 → user-secrets NEW key; rotate old (burned) |
| `Claude:Model` | `ClaudeAiService.cs:41` (fallback `claude-3-5-sonnet-20241022`), `MedicineAnalysisService.cs:184` & `HealthAnalysisService.cs:134` (fallback `claude-opus-4-20250514`) | AS = **`claude-3-haiku-20240307` (RETIRED)** | **Phase 0.8 — every Claude call currently fails** |
| `Claude:DiagnosisModel` | `AiDiagnosisService.cs:39`, `ClaudeDiagnosisService.cs:32` (fallback `claude-3-5-sonnet-20241022`) | AS = **`claude-3-haiku-20240307` (RETIRED)** | Phase 0.8 |
| `Claude:Models:{Haiku,Sonnet,Opus}:*` | **not read via IConfiguration** — `Services/AiModelConfigService.cs:22-62` **HC** duplicates the catalog (`claude-3-haiku-20240307`, `claude-3-sonnet-20240229`, `claude-3-opus-20240229`, `gemini-2.5-flash`, `gemini-2.5-pro`) | AS (unused) + HC | Phase 0.8: make `AiModelConfigService` read config, update IDs |
| Claude model **hardcoded** (no config) | `Services/MedicineInfoService.cs:430` = `claude-sonnet-4-20250514`; `Services/Doctor/DoctorPrescriptionService.cs:283` = `"claude-opus-4"` label; `ClaudeUsageMonitorService.cs:21-26` pricing table (3.x family only) | HC | Phase 0.8 grep `claude-3` + route via `ModelSelectionService` |
| Claude endpoint | `ClaudeAiService.cs:26`, `AiDiagnosisService.cs:25`, `MedicineAnalysisService.cs:31`, `HealthAnalysisService.cs:26`, `ClaudeDiagnosisService.cs:50` = `https://api.anthropic.com/v1/messages` | HC | fine (public endpoint) |
| Gemini model literals **hardcoded** | `OcrRefinementController.cs:74,86,109` (`gemini-2.5-pro`), `:257,292,412` (`gemini-2.5-flash`); `DoctorPrescriptionService.cs:86,260`; `PrescriptionScanService.cs:796`; legacy **`gemini-1.5-pro`** in `Models/MongoModels.cs:39`, `Services/ConsultationService.cs:111`, `Services/DiagnosisService.cs:183` | HC | Phase 2.4 |
| `Twilio:AccountSid/AuthToken/FromNumber` | `Services/OtpService.cs:40-42` | AS = placeholders (`YOUR_TWILIO_…`) | never configured; OTP is non-functional. Not needed for Phases 0–4. |
| `Serilog:*` | `Program.cs:17-18` (`ReadFrom.Configuration`) | AS (+ Development.json sets Debug) | file sink `logs/medconnect-.log` — Railway needs console only or a volume |
| `Logging:LogLevel:*` | framework | AS / Development.json | |
| `AllowedHosts` | framework | AS = `*` | |
| `CORS:AllowedOrigins` | **— never read.** Origins are **HC** in `Program.cs:229-231+` (`MobileApp` policy, dead) and in `ResolveAllowedOrigin` middleware (localhost, `*.booming-being-472504-s5.el.r.appspot.com`, `suhamai.com` variants; unknown → `https://app.suhamai.com`) | AS (unused) + HC | Phase 4.4: read `CORS:AllowedOrigins` (`.env.example` currently says `Cors__` — align casing to `CORS__`) |
| `FileUpload:MaxFileSizeMB/AllowedImageTypes` | — never read | AS | inert |
| GCS public URL pattern | `CloudStorageService.cs:57,72` (`https://storage.googleapis.com/{bucket}/{file}`); `Controllers/ImagesController.cs:26,59,92` **HC bucket `medconnect-images-dev`** + folders `consultations/ prescriptions/ refinements/` | HC | Phase 3 (`IFileStorage`, proxy through API) |
| Cloud SQL Proxy port | `Program.cs:42` `localhost,1433` (prod), `Dockerfile`/`start.sh` (`DB_INSTANCE_CONNECTION_NAME` env → proxy) | HC | Phase 4.2 new Dockerfile |
| `ASPNETCORE_ENVIRONMENT` | `Program.cs:34,575` (Production → Cloud SQL rewrite; Development → seeder + Swagger) | launchSettings = Development; app.yaml/Dockerfile = Production | |
| **Flutter** base URL | `medconnect_app/lib/core/constants/api_constants.dart:8-16` (live), `lib/config/api_config.dart:7-14` (dead dup), `lib/presentation/screens/consultation_detail_screen.dart:196` (HC appspot image URL) | HC — release web → `https://suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com/api` (`api.suhamai.com` commented out); else `http://127.0.0.1:5000/api` | Phase 4.6: `--dart-define=API_BASE_URL` |
| **Flutter** test creds | `lib/presentation/screens/login_screen.dart:466-521` Quick Login panel | HC | keep for dev; strip for public builds |
| **Old prod env-var overrides** (`app.yaml env_variables`, plaintext) | `ASPNETCORE_ENVIRONMENT`, `DB_INSTANCE_CONNECTION_NAME`, `GCP__ProjectId/Location/UseApplicationDefaultCredentials`, `VertexAI__Model`, `Database__Provider/InstanceConnectionName/DatabaseName/Username/Password/ServiceAccount`, `ConnectionStrings__MongoDB`, `Jwt__SecretKey/Issuer/Audience/AccessTokenExpirationMinutes/RefreshTokenExpirationDays` | AY (contains real DB password, Mongo URI, JWT key) | file → `deploy/gcp/` in Phase 4.1; values are burned |
| Other secret-bearing files | `settingsforproj` (root scratch — Mongo URI), `setup-gcp.ps1` (DB passwords), `medconnect-sa-key.json` (0 bytes, gitignored) | — | rotate per DECISIONS #7 |

---

## 3. Referenced but missing on a fresh machine — blockers by phase

| # | Missing / broken dependency | Symptom today | Resolved in |
|---|---|---|---|
| 1 | **SQL Server reachable at 127.0.0.1:51433** (was Cloud SQL Proxy → instance now deleted) | EF/Dapper connection failures; seeder warning; every authenticated call 500s | **Phase 0.2–0.4** (SQL Server 2022 in Docker, conn string via user-secrets, `dotnet ef database update`) → superseded by **Phase 1** (Postgres) |
| 2 | ~~`docker-compose.local.yml` does not exist~~ → **created 2026-08-17** (SQL Server 2022 `db` service, host port 51433, `.env` password) | needs Docker Desktop running | ✅ Phase 0.2; Phase 1.5 adds Postgres service |
| 3 | ~~`dotnet user-secrets` store — csproj had no `<UserSecretsId>`~~ → **initialised 2026-08-17**; `ConnectionStrings:SqlServer` set to the local container | new machine: re-run `dotnet user-secrets set` (store is per-user, not in repo) | ✅ Phase 0.3 |
| 4 | Fresh schema — no `Migrate()` on startup; **and EF migration 4 (`ChangeProviderIdToInt`) cannot be applied by `dotnet ef`** on SQL Server (Guid→int IDENTITY via AlterColumn) — needs the manual `database/ChangeProviderIdToInt_fresh_db.sql` between migrations 3 and 5 | `dotnet ef database update` stops at migration 4 with "To change the IDENTITY property…" | ✅ Phase 0.4 (procedure in §1b); moot in Phase 1 (fresh Npgsql initial migration) |
| 5 | Seeder creates only Doctor + Pharmacy users; Admin/Lab/Patient registered manually; seeder SQL is **T-SQL** (`IF NOT EXISTS`, `[…]`, `GETUTCDATE()`) → **will not run on Postgres** | on a fresh DB, register the 3 users (§1b) | ✅ Phase 0.4 (as-is, per DECISIONS #8); Phase 1.5b (5-role C# seeder) |
| 6 | ~~Retired Claude model IDs~~ → **fixed 2026-08-17** (`claude-haiku-4-5` / `claude-sonnet-4-6` / `claude-opus-4-8`; `AiModelConfigService` reads `Claude:Models:*` from config; the selected tier now actually reaches the API — DECISIONS #14) | live call still needs credits (row 7) | ✅ Phase 0.8 (code); verification pending credits |
| 7 | New **Claude API key** — set in user-secrets 2026-08-17, `GET /v1/models` authenticates; **org has no credit balance** → every message call returns `invalid_request_error: credit balance too low` | Claude features 400 until credits are added (§1e) | 🔄 Phase 0.5 (human: add credits) |
| 8 | ~~MongoDB unreachable / constructor hang~~ → **fixed 2026-08-18**: user-secret now `mongodb://localhost:27017/medconnect` (existing local `medconnect-mongo` container, `mongo:7`, volume `medconnect-mongo-data`); `/api/AiModels/available` → 200 in 2.7 s, `enhanced_medicine_cache`/`basic_medicine_cache` indexes created | Atlas M0 needed only for Railway (Phase 4) — §1e | ✅ |
| 9 | **Google Application Default Credentials** + GCP project with billing (`gcloud auth application-default login`) — required by `GeminiOcrService`, `GeminiMedicineService`, `GeminiDiagnosisService`, `OcrRefinementController`, `StorageClient` | OCR / Gemini diagnosis / medicine-via-Gemini throw at first call; GCS client `null` → uploads NRE | **Phase 2** (`Gemini:Mode=ApiKey`, `Gemini:ApiKey`); until then Phase 0.5 says skip OCR testing |
| 10 | **GCS bucket `medconnect-images-dev`** + public-object assumption in `ImagesController` | image upload/serve fails without GCP | **Phase 3** (`IFileStorage`, `Storage:Provider=Local`) |
| 11 | `Database:Provider` flag not wired; `Program.cs` hard-wires `UseSqlServer` + Production→Cloud-SQL-Proxy rewrite; 4 Dapper repos + `DatabaseSeeder` contain T-SQL | cannot run on Postgres | **Phase 1** (1.2, 1.4, 1.5) |
| 12 | `Twilio:*` placeholders | OTP endpoints non-functional (no auth endpoint uses OTP anyway) | Not in Phases 0–4; Phase 5 if needed |
| 13 | CORS origins hardcoded (App Engine workaround middleware); `CORS:AllowedOrigins` config ignored | new frontend origins need code edits | Phase 4.4 |
| 14 | Flutter base URL hardcoded (no `--dart-define`); prod points at appspot host | cannot target Railway URL without editing Dart | Phase 4.6 |
| 15 | `Dockerfile` downloads Cloud SQL Proxy v1 + `start.sh` sleeps 5 s waiting for it; Serilog file sink to `logs/` | wrong shape for Railway | Phase 4.2 |
| 16 | `Program.cs:102` TODO — Vertex Prediction Client never registered; `ExportService` PDF is a stub | not a Phase 0 blocker | Phase 2.6 / Phase 5 |
| 17 | ~~`flutter analyze` state unknown~~ → app **did not compile** (3 errors, fixed in 0.7 — see §1c); 245 warnings/infos remain | — | ✅ Phase 0.7 |
| 19 | ~~`medconnect_app/lib/` (95 .dart) + `assets/images/` untracked~~ → **RESOLVED 2026-08-17**: `.gitignore` fixed (`3f8cfcc`), Flutter source committed (`3ae38a0`), compile fixes (`579f56f`). Also un-ignored: `web/manifest.json`, android debug manifest, macOS AppIcon json, `Properties/launchSettings.json`, `appsettings.Development.json`, sample `flutter/lib` dirs | `MedConnect.API/appsettings.json` remains ignored on purpose (never tracked; holds burned secrets) — a secret-free version is needed (API config chunk) | ✅ DECISIONS #12 |
| 18 | ~~~28 MB of stray built JS~~ → untracked in `f1612ea` (files stay on disk, ignored) | — | ✅ |

---

## 4. Verification gate (per AGENTS.md) — checklist to tick in MIGRATION_PLAN.md

- [ ] `dotnet build` clean (warnings OK) — `cd MedConnect.API && dotnet build`
- [ ] API starts, `GET /health` → 200, `/swagger` loads
- [ ] `flutter run -d chrome` compiles
- [ ] Quick Login works for **all 5 roles** and each lands on its dashboard
- [ ] (Phase 0.8) one Claude call succeeds — e.g. `GET /api/Medicine/info/paracetamol`
- [ ] (Phase 2) one OCR scan succeeds via Gemini API key

## 5. Phase 0 findings — what was broken or forgotten (0.10, 2026-08-17)

Everything below surfaced while getting the app to run again; details in `docs/DECISIONS.md` #11–#15 and `docs/FEATURE_AUDIT.md`.

**Broken on arrival**
1. Flutter app **did not compile** (3 errors: phantom static `AppLogger.error(...)`, String→int id mismatch). Fixed minimally in 0.7 (`579f56f`).
2. `medconnect_app/lib/` (95 Dart files) and `assets/images/` had **never been in git** — root `.gitignore` template rules (`lib/`, `images/`, `*.json`, `[Dd]ebug/`) swallowed them; `appsettings.json` and `launchSettings.json` likewise. Rescued in `3f8cfcc` / `3ae38a0` / `10e3881`.
3. **Every Claude call failed** — retired model IDs in config *and* hardcoded in `AiModelConfigService`; the tier picker only ever changed `max_tokens`. Fixed in 0.8 (`f2f7cfc`).
4. EF migration 4 **cannot be applied by `dotnet ef`** on SQL Server; the original hand-written script fails on a fresh DB. New `database/ChangeProviderIdToInt_fresh_db.sql` (0.4).
5. Seeder is raw **T-SQL** and seeds only Doctor + Pharmacy (Admin/Lab/Patient registered by hand); will not run on Postgres → Phase 1.5b.
6. Unreachable Mongo **hangs** the first request to any medicine-cache controller (index creation in repository constructors) — §1e.
7. `AiModelsController`, `DiagnosisComparisonController`, `OcrRefinementController`, `ImagesController` and the minimal-API endpoints in `Program.cs` are **unauthenticated**; refresh tokens are stateless — Phase 5 security sprint (FEATURE_AUDIT B12).
8. Docs overstate: `ExportService` PDF is a stub; `MedConnect.API/README.md` marks Auth/Consultations TODO (both done); `medconnect_app/README.md` claims delivery/maps/WebSocket (none exist).

**Forgotten / never built** (→ Phase 5, FEATURE_AUDIT §3): health-analysis front-end and any Flutter caller for `MedicineController`/`HealthAnalysisController` (B1); enhanced-medicine `combinations`/`formulary` (B2); nearby-provider/guest UI (B3); role-select + Lab registration (B4); shells/appointments/documents/profile (B5); FCM/SMS (B6); CDSS treatment protocol/admission triage (B7); ad tier (B8 — product decision first); admin UI (B9); PDF export (B10); tests (B11); delivery module (B13 — EF entities only).

**Config drift**: `Database:Provider`, `CORS:AllowedOrigins`, `Claude:Models:*` (until 0.8), `FileUpload` were declared but **never read** (§2). `Program.cs` rewrites the connection string for a Cloud SQL proxy whenever `ASPNETCORE_ENVIRONMENT=Production` — Railway will trigger it (Phase 4.4). Flutter ships the raw appspot URL; `api.suhamai.com` is commented out (Phase 4.6).

**Housekeeping done during Phase 0**: ~28 MB debug JS untracked (`f1612ea`); four copies of the legacy sample tree reduced to 42 unique reference files (`4cb3358`, `d84c29c`); baseline committed in 14 chunks and `restart/railway-postgres` branched (`593aa48`).

**Still open at Phase 0 close**: Claude credits + Mongo URI (§1e); root-doc consolidation (FEATURE_AUDIT §4) and secrets scrub in tracked docs (FEATURE_AUDIT §2) deferred to their own tasks; `PhasesImp/TODO.md` is a byte-identical dup of `docs/legacy-specs/TODO.md`.

## 6. Railway — deploy & operate (Phase 4, 2026-11-29)

Full first-deploy procedure, env-var table, PostGIS rationale, Atlas notes: `deploy/railway/README.md`.
Project `medconnect` (environment `production`), services `postgres` + `api`, domain `https://api-production-042a5e68.up.railway.app`.
CLI >= 5.77, run from `MedConnect.API/` (the project link is stored per folder; `railway link` re-links elsewhere).

```powershell
railway whoami                                   # must be the account that owns the project
railway up --service api --ci                    # deploy the current WORKING TREE (not git HEAD) — streams build log
railway service list                             # deployment status of both services
railway logs --service api --lines 100           # historical; without --lines it streams forever
railway variables --service api --kv             # WARNING: prints secret values
railway variables --service api --skip-deploys --set "K=V"            # then redeploy/restart
"<secret>" | railway variables --service api --set-from-stdin KEY      # secrets without shell history
railway service restart --service api --yes      # --yes is required non-interactively
railway volume list --json                       # the plain-text listing can show stale attach info
```

Smoke test from the repo root: `./deploy/railway/Smoke-Test.ps1 -BaseUrl https://api-production-042a5e68.up.railway.app`

- `railway up` uploads the folder filtered by `.gitignore` + `.railwayignore` — **uncommitted local edits ship**; commit first so the deployed build is reproducible from git.
- Rollback: dashboard → api → Deployments → older deployment → Redeploy.
- Migrations run at boot while `MIGRATE_ON_STARTUP=true`; flip `SEED_TEST_USERS=false` (and consider `Swagger__Enabled=false`) once real pharmacy accounts exist.
- Upload/proxy check while OCR is billing-blocked: the upload 500s *after* storing; take the path from the log line `Stored N bytes at prescriptions/<guid>.jpg` → `Smoke-Test.ps1 -ObjectPath prescriptions/<guid>.jpg`.

## 7. Flutter web (Vercel) + Android pilot APK (Phase 4.6, 2026-12-05)

Both builds bake the API URL in at build time via `--dart-define=API_BASE_URL` (`api_constants.dart`).
Full web procedure, caching rationale, custom-domain steps: `deploy/web/README.md`.

```powershell
# Web → Vercel production (https://suhamai-web.vercel.app)
./deploy/web/Deploy-Web.ps1
# Android release APK (signed with the git-ignored android/key.properties + app/keystore/suhamai-release.keystore)
cd medconnect_app; flutter build apk --release --dart-define=API_BASE_URL=https://api-production-042a5e68.up.railway.app/api
# → medconnect_app/build/app/outputs/flutter-apk/app-release.apk  (sideload: copy to phone, allow "install unknown apps")
```

- Without the define, release web falls back to the dead App Engine host and every other build to `127.0.0.1:5000` — always pass it for anything leaving this machine.
- A new web origin (preview URL, custom domain) must be added on Railway as `CORS__AllowedOrigins__N` (N ≥ 8); the native Android app is not subject to CORS.
- Changing the API host means rebuilding web **and** reinstalling the APK.
