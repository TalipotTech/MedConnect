# CLAUDE.md — MedConnect / Suham.AI

> Context file for Claude Code (and any AI coding agent). Read fully before making changes.
> Companion files: `AGENTS.md` (agent-agnostic mirror), `docs/MIGRATION_PLAN.md`, `docs/DECISIONS.md`.

## 1. What this project is

**MedConnect (brand: Suham.AI)** — AI-powered medical platform for the Indian (Kerala-first) market.

- **Backend**: .NET 8 REST API in `MedConnect.API/` — JWT auth (BCrypt), EF Core + Dapper, Serilog
- **Frontend**: Flutter app in `medconnect_app/` (package `suhamai`) — iOS / Android / Web (PWA); Riverpod + GoRouter + Dio
- **Databases**: PostgreSQL (structured data — see §4 migration) + MongoDB Atlas (documents: prescription scans, medicine cache, chat sessions, diagnosis docs)
- **AI**:
  - Gemini (`gemini-3.7-flash` default, `gemini-3.1-pro-preview` refinement — 3-series since Phase 2) → OCR of handwritten prescriptions / clinical notes
  - Claude (Haiku / Sonnet / Opus via direct HTTP to `api.anthropic.com`) → medicine info, diagnosis, chatbot, health analysis
  - Model selection is runtime-configurable via `ModelSelectionService` + `AiModelsController`. ALL new AI features must route through this layer — never hardcode a model or call an AI provider from the frontend.
- **Roles**: Admin, Doctor, Patient, Pharmacy, Lab, DeliveryAgent

## 2. Current mission (in strict order — do not jump ahead)

1. **Phase 0 — Run locally again** after a 7-month gap (dev stopped Jan 21, 2026). Local SQL Server in Docker + local API + Flutter web. Goal: see the app working, re-learn the flows.
2. **Phase 1 — Migrate DB back to PostgreSQL** (project originally used PgSQL; SQL Server was adopted for a HIMS integration that is now handled via API instead of a shared DB).
3. **Phase 2 — Swap Vertex AI → Gemini API key** (`generativelanguage.googleapis.com`). Same models, same prompts; only auth/endpoint change. Removes the GCP billing dependency that killed the project.
4. **Phase 3 — Storage abstraction** (GCS → pluggable: local volume for now, R2/GCS later).
5. **Phase 4 — Deploy API to Railway** (Docker), Flutter web to Vercel/Netlify.
6. **Phase 5 — Feature work resumes** (only after 0–4 are verified).

## 3. Hard rules — portability & preservation

These exist so we can later move to GCP / Azure / anywhere **without rewriting**:

- **NEVER delete GCP artifacts.** Move them to `deploy/gcp/` instead: `app.yaml`, `dispatch.yaml`, `.gcloudignore`, `nginx.conf`, `iam-policy.yaml`, `Deploy-MedConnect.ps1`, `Deploy-Flutter-Production.ps1`, `Force-Deploy-Web.ps1`, `Start-SqlServerProxy.ps1`, `setup-gcp.ps1`, `Android-Deploy.ps1` (→ `deploy/android/`).
- **NEVER delete the SQL Server EF migrations.** Archive to `MedConnect.API/Migrations_SqlServer_Archive/` (excluded from build via csproj `<Compile Remove>`), generate fresh PostgreSQL migrations in `Migrations/`.
- **All environment-specific values come from configuration** (`appsettings.json` defaults + env-var overrides using the `Section__Key` convention). No hardcoded URLs, keys, buckets, or connection strings in code. Railway env vars, GCP app.yaml env vars, and local `.env` must all be able to drive the same binaries.
- **Provider switches are config flags, not code edits**:
  - `Database:Provider` = `Postgres` | `SqlServer` (keep both EF provider packages referenced)
  - `Gemini:Mode` = `ApiKey` | `VertexAi` (keep the Vertex code path compiled but inactive)
  - `Storage:Provider` = `Local` | `GCS` | `R2` (behind `IFileStorage`)
- **Secrets**: never commit. Local dev uses `dotnet user-secrets` or a git-ignored `.env`. Railway uses dashboard env vars. Existing committed secrets are known-compromised and will be rotated before public launch (tracked in `docs/DECISIONS.md`); do not add new ones.
- **Do not "clean up" code you weren't asked to touch.** The repo has known dead code (duplicate screens, unused deps, `lib/screens/` vs `presentation/screens/`); removal happens as its own reviewed task, not as a side effect.

## 4. Key architecture facts (verify against code, don't assume)

- 16 controllers + minimal-API endpoints in `Program.cs` (⚠️ some minimal-API endpoints are UNAUTHENTICATED — known security debt, fix scheduled post-deployment; don't add new endpoints there)
- ~30 services in `Services/`: `GeminiOcrService`, `OcrCacheService`, `ModelSelectionService`, `ClaudeAiService`, `MedicineInfoService`, `MedicineAnalysisService`, `HealthAnalysisService`, `AiDiagnosisService`, `ClaudeUsageMonitorService`, `DiagnosisService`, `DiagnosisComparisonService`, `CloudStorageService`, `OtpService`, `ExportService` (PDF export = stub), `Services/Doctor/DoctorPrescriptionService`
- Dapper repositories in `Repositories/` — ⚠️ raw SQL here needs manual review during the Postgres migration (EF migrations regenerate cleanly; Dapper SQL does not)
- EF Core context: `Data/MedConnectDbContext.cs`, snake_case tables: Users, Doctors, Patients, Consultations, Prescriptions, Pharmacies, Labs, LabResults, Providers, ProviderPatientLinks, PrescriptionRefs, OtpVerifications, AuditLogs, ProviderPrescriptions, DiagnosisSessions, DiagnosisVersions, Deliveries, DeliveryAgents, DataAccessGrants, JsonDocuments
- MongoDB models in `Models/MongoDB/`: PrescriptionDocument, DiagnosisDocument, DiagnosisComparisonDocument, EnhancedMedicineCache, BasicMedicineCache
- Prescription pipeline: image → storage upload → Gemini OCR → `PrescriptionDocument` (Mongo) → Claude enhanced-medicine enrichment (versioned cache) → optional Gemini Pro refinement (whole or region)
- Flutter: base URL in `lib/core/constants/api_constants.dart` (`lib/config/api_config.dart` is a DEAD duplicate — ignore it); Dio client in `lib/core/network/api_client.dart` with 401 → refresh → replay; tokens in `flutter_secure_storage`
- Known frontend loose ends are catalogued in `PROJECT_STATUS.md` §4c — do not fix opportunistically

## 4b. Real configuration names (verified against actual appsettings.json — use THESE)

- Connection strings: `ConnectionStrings:SqlServer` (local, port 51433 via old proxy convention), `ConnectionStrings:SqlServerProduction` (dead Cloud SQL socket path), `ConnectionStrings:MongoDB`. The Postgres migration adds `ConnectionStrings:Postgres`.
- `Database:Provider` ALREADY EXISTS (currently `"SqlServer"`) — extend its handling, don't invent a new key. `Database` section also carries Cloud SQL fields (InstanceConnectionName, ServiceAccount) — leave them; they're inert off GCP.
- Gemini model names live under `VertexAI:` (Model / FlashModel=`gemini-3.7-flash` / ProModel=`gemini-3.1-pro-preview` / MaxRetries / Temperature — section name is historical, BOTH modes read it). Transport: `Gemini:Mode` = `ApiKey` (default) | `VertexAi`, key in `Gemini:ApiKey` via user-secrets.
- CORS section is `CORS:AllowedOrigins` (uppercase CORS).
- `GCP:` section (ProjectId, BucketName=`medconnect-images-dev`, ServiceAccountKeyPath) — inert off GCP, preserved.
- ⚠️ **KNOWN BUG**: `Claude:Model`, `Claude:DiagnosisModel`, and `Claude:Models:*` reference RETIRED models (`claude-3-haiku-20240307`, `claude-3-sonnet-20240229`, `claude-3-opus-20240229`). All Claude calls fail until these are updated to current IDs (e.g., `claude-haiku-4-5`, `claude-sonnet-4-5`, `claude-opus-4-5` — verify current names at docs.claude.com before setting). Fix in Phase 0.
- Committed secrets in appsettings.json (SQL password, Mongo URI, JWT key, Claude key) are known-burned; never reuse them for new environments.

## 5. Local development (Phase 0 target state)

```bash
# 1. Local PostgreSQL (default since Phase 1; PostGIS image, host port 55432).
#    SQL Server path still exists: Database:Provider=SqlServer + `up -d db`.
docker compose -f docker-compose.local.yml up -d postgres

# 2. API — Swagger at http://localhost:5000/swagger
cd MedConnect.API && dotnet run

# 3. Flutter web
cd medconnect_app && flutter pub get && flutter run -d chrome
```

Seeded test users (Quick Login panel exists in the app):

| Role | Phone | Password |
|---|---|---|
| Admin | +919900000001 | AdminTest@123 |
| Doctor | 9876543210 | Doctor@123 |
| Pharmacy | 9876543212 | Pharmacy@123 |
| Lab | +918800000001 | LabTest@123 |
| Patient | 9876543211 | Patient@123 |

## 6. Conventions

- C#: existing style of the repo; async suffix `Async`; DTOs in `DTOs/`; keep the tolerant JSON converters in `EnhancedMedicineDTOs.cs` (they defend against Claude returning strings where objects are expected)
- Flutter: new screens under `lib/presentation/screens/`; state via Riverpod providers in `core/providers/`
- Commits: small, single-purpose, imperative mood (`Migrate EF provider to Npgsql`, not `updates`)
- After every phase: `dotnet build` + run + role-login smoke test before moving on
- When uncertain about legacy behavior, read `PROJECT_STATUS.md` and `.github/copilot-instructions.md` first, then the code — in that order

## 7. What NOT to do

- Don't call AI providers from Flutter/browser code (Mediscribe's exposed-key mistake — all AI goes through the .NET API)
- Don't re-introduce Cloud SQL proxy, App Engine assumptions (Origin-header stripping workarounds in `Program.cs` CORS middleware can be simplified for Railway, but keep the old middleware in `deploy/gcp/notes.md` for reference)
- Don't touch HIMS (separate product, SQL Server, sold to clinics) — integration with it is REST-only
- Don't start Phase 5 features (medicine search portal, Mediscribe chat port, pharma ads) until Phases 0–4 are green

## 8. Product direction update (2026-11-27) — Mediscribe consolidation

- The web front end of suhamai.com will be the **Mediscribe React app** (separate repo), ported onto
  this API. This API is the single back end for web, the Flutter pharmacy scanner, and future clients.
- The Flutter app is narrowing to a pharmacy camera scanner (on probation). Don't add new
  patient/doctor screens to Flutter.
- API-side scope and rules for that port: `docs/MEDISCRIBE_PORT.md`. Do not start it before
  Phase 4 (Railway) is complete.
- Never break existing endpoints the Flutter app uses while adding `/api/v1/assist`, `/directory`, `/lens`.
- Production DB scripts go under `DBScripts/<year>/<MMM-YY>/` (or `DBScripts/<year>/<feature>/<MMM-YY>/`).
