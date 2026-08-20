# FEATURE_AUDIT.md — legacy specs & docs vs. what the code actually does

> Phase 0.9 (2026-08-17). Read-only reconciliation of `docs/legacy-specs/**`, `PhasesImp/`, `claudemedanalysissample/`
> and the ~80 root-level `*.md` files against `MedConnect.API/` and `medconnect_app/lib/`.
> This is the **Phase 5 backlog source of truth**. No code was changed. Method + per-file tables in §4–§9.
>
> Status legend: **IMPLEMENTED** · **PARTIAL** (what exists / what's missing) · **NOT IMPLEMENTED** (pure spec or standalone sample never integrated) ·
> **SUPERSEDED** (describes an approach the code moved past) · **DUPLICATE** (of another audited file) · **NOISE** (build/IDE output).
> Action legend: keep as reference · backlog (Phase 5) · archive · delete.
> "delete" here means *safe to remove from the repo* — but per CLAUDE.md §3 nothing is deleted as a side effect; cleanup is its own reviewed task.

---

> **Post-audit cleanup (2026-08-17, human-approved):** the sample-app trees under `docs/legacy-specs/` were deleted (all DUPLICATE/NOISE rows below plus the superseded sample `backend/` — 123 files). The ~42 unique reference artifacts were kept and flattened; table paths below are as audited. Path map: `AdRevenueModel/Suhamai-v2-Complete/.../backend/{Controllers,Services}/*` → `AdRevenueModel/backend-samples/`; `.../docs/AD_REVENUE_SYSTEM.md` → `AdRevenueModel/`; `.../flutter/lib/**/health_analysis*` → `AdRevenueModel/flutter-health-analysis-samples/`; `Suhamai-v2-Complete/suhamai-v2/flutter/lib/**` → `flutter-v2-shell-samples/`. The two sample `Program.cs` files carrying the burned Claude key were among the deletions (root `claudemedanalysissample/` still has copies — untouched, outside scope). `PhasesImp/` untouched.

## 1. Headline findings

1. **The spec corpus is ~75% duplicates.** `docs/legacy-specs/` holds three copies of the same `Suhamai-v2-Complete/suhamai-v2/` tree (under `AdRevenueModel/`, `Clinical Decision Support System/`, and top-level), plus `Suhamai-v2-Implementation/` (a byte-identical subset) and `PhasesImp/` (PRD/TODO copies) and a **fourth** copy at repo root `claudemedanalysissample/`. Verified with `diff -rq` / md5. Unique artifacts across the whole corpus: ~45 files. Everything else is DUPLICATE or NOISE (`obj/`, `.vs/`, sample `.csproj`s).
2. **Nothing from the sample backend was integrated verbatim.** Every sample `Suhamai.Api` class was re-implemented under MedConnect names (`SuhamaiDbContext`→`MedConnectDbContext`, `PrescriptionController`→`PrescriptionScanController`+`PrescriptionsController`, `MongoDbContext`→`IMongoDatabase`+repositories). Only `ClaudeAiService`/`GeminiOcrService` kept their names, as independent rewrites. `MedicineController` + `MedicineAnalysisService` are the one clean 1:1 match (same six endpoints/methods).
3. **Big never-built clusters (→ Phase 5 backlog):**
   - **Ad / sponsored-content revenue tier** — zero code (`AdManagementController`, `SponsoredContentService`, `sponsoredContent` JSON, both AD-REVENUE docs). Greenfield.
   - **Flutter "v2 shell"** — guest/unauthenticated mode, location + nearby-provider discovery (backend `ProviderController.nearby` exists, no client), role-selection registration, bottom-nav shells, hospital role, appointments, documents vault, profile, push notifications (FCM), AI health-alert banner. The real app is a login-gated, flat-route scan-and-diagnose app.
   - **Health analysis front-end** — backend `HealthAnalysisController` (3 routes) and `MedicineController` (7 routes) have **no Flutter caller**; `health_analysis_models.dart` / `medicine_analysis_models.dart` are orphaned. Spec ships repo + provider + 2 screens + 911-line widget lib.
   - **Enhanced medicine, second half** — `combinations` (FDC), `formulary` (Jan Aushadhi / price control / insurance), `sponsoredContent` blocks have no DTO/prompt; only `basicInfo` + `brands` were ported.
   - **CDSS extras** — treatment protocol (severity grading, prognosis, discharge criteria), admission-need scoring, phased treatment plan, patient-education blocks. Core CDSS (differential dx, red flags, contraindications, drug interactions, dosage) **is** implemented under `AiDiagnosisService`/`ClaudeDiagnosisService`/`GeminiDiagnosisService`/`DiagnosisComparisonService`.
   - **Provider registration API** — `AuthController.register` has no Lab-profile branch; DTO lacks the geo/clinic fields `PROVIDER_REGISTRATION_API.md` documents.
   - **Admin portal** — usage stats API exists (`ClaudeUsageController`), no UI, no GCP monitoring.
   - **Tests** — `FLUTTER_TESTING_GUIDE.md` describes flows; only the placeholder `widget_test.dart` exists.
4. **Five root docs describe a Python/FastAPI backend that does not exist in this repo** (`QUICK_START`, `SETUP_GUIDE`, `MVP_SETUP_GUIDE`, `PROJECT_SUMMARY`, `SETUP_STATUS`, plus `PhasesImp/MedConnect_Technical_Reference.md`, `medconnect-v2.1-spec.md`, the mermaids). Historical, not merely stale — **but** their PostgreSQL schemas are the most detailed Postgres artifacts in the repo and are useful for Phase 1.
5. **Docs overstate in three places** worth correcting rather than archiving: `MedConnect.API/README.md` still marks Auth/Consultations as TODO (both complete); `OCR_ADVANCED_FEATURES_SUMMARY.md` / `OCR_TESTING_GUIDE.md` claim PDF export (stub — `ExportService.cs:25`); `medconnect_app/README.md` claims delivery tracking, nearby-pharmacy maps, WebSocket notifications (none in `lib/`).
6. **`MULTI_MODEL_IMPLEMENTATION_SUMMARY.md` (OCR Flash/Pro auto-routing, `ModelSelectionService`) and `MULTI_MODEL_IMPLEMENTATION_COMPLETE.md` / `_QUICK_REFERENCE.md` (medicine-info tier picker, `AiModelConfigService`) are two different subsystems** despite the names — keep both, rename to disambiguate.

## 2. 🔴 Secrets found in tracked docs/samples (scrub before any public repo)

All are the **known-burned** credentials (DECISIONS #7) — nothing new leaked, but they should be redacted when the rotation sprint runs:

| File | What |
|---|---|
| `docs/legacy-specs/AdRevenueModel/Suhamai-v2-Complete/suhamai-v2/samples/EnhancedMedicine/Program.cs` | hardcoded `sk-ant-api03-…` |
| `docs/legacy-specs/AdRevenueModel/Suhamai-v2-Complete/suhamai-v2/samples/MedicineAnalysis/Program.cs` | same key |
| `claudemedanalysissample/Program.cs`, `claudemedanalysissample/Suhamai-v2-Complete/suhamai-v2/samples/MedicineAnalysis/Program.cs` | same key (tracked since Jan 2026) |
| `docs/legacy-specs/AdRevenueModel/.../backend/appsettings.json` | same key — **git-ignored, never committed** |
| `SETUP_STATUS.md`, `SQLSERVER_MIGRATION_GUIDE.md` | plaintext DB password + Mongo Atlas URI |
| `ANDROID_SDK_SETUP.md` | plaintext release keystore password (`android/key.properties` also on disk, ignored) |
| `DEPLOYMENT_STATUS.md`, `IMPLEMENTATION_COMPLETE.md`, `.github/copilot-instructions.md` | seeded test-account passwords (low risk; same as CLAUDE.md §5) |

## 3. Phase 5 backlog (derived — ranked by evidence of intent × missing effort)

| # | Item | Spec source | What exists today |
|---|---|---|---|
| B1 | Health-analysis Flutter feature (repo, provider, screens, widgets) + wire `MedicineController`/`HealthAnalysisController` to the app | AdRevenueModel `flutter/lib/features/health_analysis/**`, `AI_ANALYSIS_QUICK_START.md` | backend routes; orphaned Dart models |
| B2 | Enhanced medicine part 2: `combinations`, `formulary`, richer `HealthAnalysisService` (document analysis, patient history, tests, specialists) | `EnhancedMedicineService.cs`, `sample-paracetamol-enhanced-output.json`, sample `HealthAnalysisService.cs` (811 vs 421 lines) | `MedicineInfoService.GetEnhancedMedicineInformationAsync`, `EnhancedMedicineDTOs` |
| B3 | Location / nearby-provider discovery UI (+ guest home) | `location_service.dart`, `nearby_provider_model.dart`, `guest_home_screen.dart`, `category_chips.dart` | `ProviderController` `nearby` endpoint; `geolocator`/`google_maps_flutter` in pubspec unused |
| B4 | Registration flow: role picker → provider registration incl. Lab + geo/clinic fields | `role_selection_screen.dart`, `PROVIDER_REGISTRATION_API.md` | orphan `register_screen.dart`; `/register` route missing; `AuthController.register` no Lab branch |
| B5 | Bottom-nav shells per role, appointments, documents vault, profile screens | `patient_shell.dart`, `app_router.dart`, `stubs.dart` | flat GoRouter, no shells |
| B6 | Push notifications (FCM) + SMS/OTP wiring | `notification_service.dart`, `TODO.md` | `OtpService` exists, Twilio placeholders, no Firebase |
| B7 | CDSS extras: treatment protocol, admission triage, phased plan, patient education | `ClinicalDecisionSupportService.cs` `GetTreatmentProtocolAsync`/`AssessAdmissionNeedAsync` | core CDSS implemented |
| B8 | Ad / sponsored-content revenue tier (campaign CRUD, impressions/clicks, billing) | `AD-REVENUE-MODEL.md`, `AD_REVENUE_SYSTEM.md`, `AdManagementController.cs`, `SponsoredContentService.cs` | nothing — greenfield; **product decision first** |
| B9 | Admin portal UI (usage/cost, provider verification queue) | `PhasesImp/MedConnect-Admin-README.md`, `TODO.md` | `ClaudeUsageController` stats API only |
| B10 | PDF export (`ExportService` stub) | `OCR_ADVANCED_FEATURES_SUMMARY.md` | FHIR export real, PDF returns TODO |
| B11 | Automated tests (backend + Flutter) | `FLUTTER_TESTING_GUIDE.md` | placeholder `widget_test.dart` only |
| B12 | Security: authorize minimal-API endpoints + 4 unprotected controllers; refresh-token store | `JWT_AUTHORIZATION_GUIDE.md` | already in MIGRATION_PLAN Phase 5 security sprint |
| B13 | Delivery module (entities exist in EF: `Delivery`, `DeliveryAgent`, `DataAccessGrant`) | `PhasesImp/medconnect-v2.1-spec.md`, `medconnect_app/README.md` | tables only, no API/UI |
| B14 | Add-patient UX gap: doctor creates a patient (`POST /api/patients` 201) but the list (`GET /api/patients/search`) hides them until a consultation exists (`PatientsController.cs:134` consultation-scoped filter, verified live 2026-08-20). Options: post-create navigate to detail screen, or `CreatedByUserId` column + include own-created in search | PROJECT_STATUS §4c | create + search + detail endpoints all work; only the filter/UX interplay |

## 4. Consolidation recommendations for root docs (no action taken)

Near-duplicate clusters — keep the first, archive the rest (into `docs/archive/` in a future housekeeping task):
- `ENHANCED_MEDICINE_ARCHITECTURE` (unique diagrams) + `ENHANCED_MEDICINE_FEATURE_IMPLEMENTATION` ← `_IMPLEMENTATION_SUMMARY`, `_QUICK_REFERENCE`
- `DOCTOR_PRESCRIPTION_IMPLEMENTATION` ← `_FEATURES`, `_QUICK_REFERENCE`
- `PRESCRIPTION_LAB_IMPLEMENTATION` ← `_QUICK_REFERENCE`, `_QUICK_START`
- `PRESCRIPTION_SCAN_ENHANCEMENT_SUMMARY` ← `_QUICK_GUIDE`
- `ROLE_BASED_DASHBOARD_IMPLEMENTATION` ← `ROLE_BASED_AUTHENTICATION_TESTING`, `QUICK_START_ROLE_DASHBOARDS`, `IMPLEMENTATION_COMPLETE` (misnamed — it *is* the role-dashboard doc)
- `PROVIDER_IMPLEMENTATION_SUMMARY` ← `PROVIDER_SETUP_COMPLETE`
- `ANDROID_DEPLOYMENT_GUIDE` + `ANDROID_SDK_SETUP` ← `ANDROID_QUICK_START`
- `DEPLOYMENT_GUIDE` ← `DEPLOYMENT_QUICK_REFERENCE`, `DEPLOYMENT_STATUS`, `gcpdeploy/DEPLOYMENT-GUIDE`, `gcpdeploy/QUICK-START`, `PRODUCTION_DEPLOYMENT_STATUS`, `WEB_APP_DEPLOYED` (all GCP-era; move with the GCP artifacts to `deploy/gcp/` in Phase 4.1)
- `SQLSERVER_MIGRATION_GUIDE` ← `SQLSERVER_QUICKSTART` (both become the reverse-map for Phase 1)
- `FLUTTER_IMPLEMENTATION_SUMMARY` ← `FLUTTER_QUICK_REFERENCE` (both stale: `api_service.dart` → `api_client.dart`)
- `MedConnect.API/VERTEX_AI_INTEGRATION` ← `README_OCR`
- Python-era set: `QUICK_START`, `SETUP_GUIDE`, `MVP_SETUP_GUIDE`, `PROJECT_SUMMARY`, `SETUP_STATUS`, `DOTNET_MIGRATION_COMPLETE`, `FLUTTER_INTEGRATION_GUIDE`, `FLUTTER_ISSUE_RESOLUTION_SUMMARY` → archive as history (keep `SETUP_GUIDE`/`PhasesImp/MedConnect_Technical_Reference` for their Postgres schema).

Cross-check with `PROJECT_STATUS.md` §9 "stale/superseded" list: confirmed — `PRODUCTION_DEPLOYMENT_STATUS`, `WEB_APP_DEPLOYED`, `SETUP_STATUS`, `DOTNET_MIGRATION_COMPLETE` are SUPERSEDED/archive; the "most useful" list there holds (all IMPLEMENTED/keep).

---

## 5. Table — `docs/legacy-specs/` core (Suhamai v2), `Suhamai-v2-Implementation/`, `PhasesImp/`

| File | Feature | STATUS | Evidence | Action |
|---|---|---|---|---|
| `docs/legacy-specs/ARCHITECTURE.md` | Flutter arch: 5 roles, shells, guest home, wireframes | PARTIAL | `medconnect_app/lib/config/router.dart` has flat routes, no shells/bottom-nav; no guest/hospital screens | keep as reference |
| `docs/legacy-specs/IMPLEMENTATION_SUMMARY.md` | Build log of the Suhamai v2 sample Flutter tree | PARTIAL | Describes `Suhamai-v2-Complete/.../flutter/lib`; only dashboards/auth landed in `medconnect_app/lib/presentation/screens` | archive |
| `docs/legacy-specs/PRD-SuhamAI-v2.0.md` | Master v2 PRD: provider+patient scan, chat, share, schema | PARTIAL | `MedConnect.API/Controllers/PrescriptionScanController.cs`, `Services/AiChatService.cs`, `Data/MedConnectDbContext.cs` | keep as reference |
| `docs/legacy-specs/TODO.md` | Backlog + GCP/Azure setup, admin dashboard, SMS, push | SUPERSEDED | GCP App Engine/Cloud SQL path dropped per `CLAUDE.md`; `Services/OtpService.cs` unwired, no push/admin | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/PRD-SuhamAI-v2.0.md` | v2 PRD copy | DUPLICATE (of `docs/legacy-specs/PRD-SuhamAI-v2.0.md`) | md5 identical | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/TODO.md` | v2 TODO copy | DUPLICATE (of `docs/legacy-specs/TODO.md`) | md5 identical | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/ARCHITECTURE.md` | Flutter arch copy | DUPLICATE (of `docs/legacy-specs/ARCHITECTURE.md`) | md5 identical | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/IMPLEMENTATION_SUMMARY.md` | Impl summary copy | DUPLICATE (of `docs/legacy-specs/IMPLEMENTATION_SUMMARY.md`) | md5 identical | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Program.cs` | ASP.NET host: EF+Mongo+JWT+AI DI wiring | PARTIAL — differently-named equivalent `MedConnect.API/Program.cs` | Real Program.cs wires `MedConnectDbContext`, `IMongoClient`, JWT, `StorageClient`; sample `Suhamai.Api` never integrated | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Data/SuhamaiDbContext.cs` | Relational schema: users, providers, patients, links, otp, audit | PARTIAL — equivalent `MedConnect.API/Data/MedConnectDbContext.cs` | All 7 DbSets present there | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Data/MongoDbContext.cs` | Mongo context: prescriptions, chatSessions, medicineCache + TTL | PARTIAL — no context class; equivalent is `IMongoDatabase` DI + repositories | `Program.cs` registers IMongoDatabase; `Repositories/BasicMedicineCacheRepository.cs`, `EnhancedMedicineCacheRepository.cs` | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Controllers/PrescriptionController.cs` | Scan/view/share prescription endpoints | PARTIAL — equivalents `PrescriptionsController.cs` + `PrescriptionScanController.cs` | sample class never integrated | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Services/ClaudeAiService.cs` | Claude medicine info + chatbot + cache | PARTIAL — same-named `MedConnect.API/Services/ClaudeAiService.cs` exists | Also `AiChatService.cs`, `MedicineInfoService.cs`; sample is an earlier standalone variant | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Services/GeminiOcrService.cs` | Gemini OCR w/ Flash→Pro confidence fallback | PARTIAL — same-named `MedConnect.API/Services/GeminiOcrService.cs` exists | Real service + `ModelSelectionService.cs`, `OcrDataValidator.cs`; Vertex auth superseded by API key (Phase 2) | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/appsettings.json` | Config: SqlServer, Mongo, VertexAI, Twilio, GCS bucket | SUPERSEDED | git-ignored; `MedConnect.API/appsettings.json` is real | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/backend/Suhamai.Api.csproj` | Sample project file | SUPERSEDED | `MedConnect.API/MedConnect.API.csproj` is real | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/main.dart` | App bootstrap: Hive init, FCM init, orientation lock | PARTIAL — equivalent `medconnect_app/lib/main.dart` | Real main.dart has no Hive and no Firebase | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/app.dart` | MaterialApp.router + light/dark themes | PARTIAL — equivalent `lib/config/theme.dart` + `main.dart` | go_router via `lib/config/router.dart`; no dark theme | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/config/routes/app_router.dart` | 5 role shells, onboarding, appointments, documents, profile routes | PARTIAL — equivalent `lib/config/router.dart` | 25 flat routes, no shell/bottom-nav, no appointment/documents/profile/hospital | backlog (Phase 5) B5 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/config/theme/app_colors.dart` | Brand color palette | PARTIAL — equivalent `lib/config/theme.dart` | class never integrated | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/core/enums/user_role.dart` | 6-role enum incl. guest & hospital | PARTIAL — roles are plain strings in real app | `lib/core/providers/auth_provider.dart`, `data/models/user_model.dart`; no guest/hospital | backlog (Phase 5) B4/B5 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/data/datasources/remote/api_client.dart` | Dio client + auth/refresh interceptors | PARTIAL — equivalent `lib/core/network/api_client.dart` | sample class never integrated | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/data/models/user/user_model.dart` | Hive-persisted user model | PARTIAL — equivalent `lib/data/models/user_model.dart` (json_serializable) | no Hive | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/data/models/location/nearby_provider_model.dart` | Nearby provider model w/ geo distance | NOT IMPLEMENTED (standalone sample) | only `ProviderController.cs` nearby endpoint | backlog (Phase 5) B3 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/providers/auth_provider.dart` | Riverpod auth state, onboarding flag | PARTIAL — equivalent `lib/core/providers/auth_provider.dart` | no onboarding/guest state | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/auth/screens/role_selection_screen.dart` | Role picker as first registration step | NOT IMPLEMENTED (standalone sample) | `auth/register_screen.dart` orphan; no role picker route | backlog (Phase 5) B4 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/home/screens/guest_home_screen.dart` | Guest home: search + nearby providers | NOT IMPLEMENTED (standalone sample) | `/` → splash → login; no guest mode | backlog (Phase 5) B3 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/home/widgets/category_chips.dart` | Provider-category chips + nearby list | NOT IMPLEMENTED (standalone sample) | no consumer in `medconnect_app/lib` | backlog (Phase 5) B3 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/home/widgets/nearby_widgets.dart` | Same chips + provider cards, stateless variant | NOT IMPLEMENTED; intra-spec dup of `category_chips.dart` | both declare `class CategoryChips` | delete |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/dashboards/patient/screens/patient_home_screen.dart` | Patient dashboard w/ health alert + quick actions | PARTIAL — equivalent `patient_dashboard_screen.dart` | lacks alert banner / appointment cards | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/dashboards/patient/widgets/patient_widgets.dart` | HealthAlertBanner, QuickActionCard, appointment/prescription cards | NOT IMPLEMENTED (standalone sample) | no equivalents in `lib/presentation/widgets` | backlog (Phase 5) B1/B5 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/dashboards/pharmacy/screens/pharmacy_home_screen.dart` | Pharmacy dashboard w/ stats | PARTIAL — equivalent `pharmacy_dashboard_screen.dart` | stats tiles not built | archive |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/features/stubs.dart` | Stubs: splash, onboarding, register, doctor/lab/hospital homes, scan, appointment, documents, profile | PARTIAL | splash/doctor/lab dashboards exist; no onboarding/hospital/appointment/documents/profile | backlog (Phase 5) B5 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/shared/layouts/patient_shell.dart` | Bottom-nav shell wrapper for patient routes | NOT IMPLEMENTED (standalone sample) | no `BottomNavigationBar`/`NavigationBar` in `lib` | backlog (Phase 5) B5 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/services/ai_health_service.dart` | AI health-alert engine from document analysis | PARTIAL — backend exists, no client alert engine | `Services/HealthAnalysisService.cs`, orphaned `health_analysis_models.dart` | backlog (Phase 5) B1 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/services/location_service.dart` | GPS + nearby provider search service | NOT IMPLEMENTED (standalone sample) | `geolocator`/`google_maps_flutter` in pubspec but unused | backlog (Phase 5) B3 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/lib/services/notification_service.dart` | Firebase FCM + local push notifications | NOT IMPLEMENTED (standalone sample) | no firebase deps, no FCM code | backlog (Phase 5) B6 |
| `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/flutter/pubspec.yaml` | Sample deps: hive, firebase, retrofit, geocoding | SUPERSEDED | `medconnect_app/pubspec.yaml` is real | delete |
| `docs/legacy-specs/Suhamai-v2-Implementation/**` — 10 files | Backend subset + PRD + TODO | DUPLICATE (of `Suhamai-v2-Complete/suhamai-v2/`) | all 10 md5s identical | delete |
| `PhasesImp/PRD-SuhamAI-v2.0.md` | v2 PRD + 3 extra lines of original "next ToDos" intent | DUPLICATE (superset of `docs/legacy-specs/PRD-SuhamAI-v2.0.md`) | diff = lines 27-29 only — **if one PRD survives, keep this one** | keep as reference |
| `PhasesImp/TODO.md` | v2 TODO copy | DUPLICATE (of `docs/legacy-specs/TODO.md`) | md5 identical | delete |
| `PhasesImp/MedConnect-Admin-README.md` | Admin portal: GCP monitoring, token/cost tracking, alerts | PARTIAL | `Controllers/ClaudeUsageController.cs` + `Services/ClaudeUsageMonitorService.cs` stats API; no UI | backlog (Phase 5) B9 |
| `PhasesImp/MedConnect_Technical_Reference.md` | Python/FastAPI + Postgres + Mongo + Vertex full reference | SUPERSEDED | backend is .NET 8; **Postgres schema section useful for Phase 1** | keep as reference |
| `PhasesImp/medconnect-v2.1-spec.md` | v2.1 spec: FastAPI, integer IDs, Docker, delivery module | SUPERSEDED | `Models/Delivery.cs` exists in EF only, no delivery UI/API | keep as reference |
| `PhasesImp/medconnect-v2-architecture.mermaid` | System architecture diagram (FastAPI microservices, delivery) | SUPERSEDED | monolithic `MedConnect.API` | archive |
| `PhasesImp/medconnect-data-flow.mermaid` | OCR data-flow diagram (GCS → Postgres ref → Gemini → Mongo) | PARTIAL | matches `PrescriptionScanService.cs` + `CloudStorageService.cs`, but SQL Server not Postgres today | keep as reference |

## 6. Table — `docs/legacy-specs/AdRevenueModel/`

| File | Feature | STATUS | Evidence | Action |
|---|---|---|---|---|
| `docs/legacy-specs/AdRevenueModel/AD-REVENUE-MODEL.md` | Pharma ad revenue streams, placements, pricing | NOT IMPLEMENTED | zero hits for sponsor/advert/revenue/campaign/monetiz in `MedConnect.API/` and `medconnect_app/lib/` | backlog (Phase 5) B8 |
| `docs/legacy-specs/AdRevenueModel/EnhancedMedicineService.cs` | Claude enhanced medicine: brands, combinations, formulary, ads | PARTIAL (differently-named equivalent) | `Services/MedicineInfoService.cs:331` `GetEnhancedMedicineInformationAsync`; `DTOs/EnhancedMedicineDTOs.cs`; `Models/MongoDB/EnhancedMedicineCache.cs` | keep as reference |
| `docs/legacy-specs/AdRevenueModel/sample-paracetamol-enhanced-output.json` | Sample enhanced-medicine JSON payload | PARTIAL | `basicInfo`/`brands` map to `EnhancedMedicineDTOs.cs`; `combinations`/`formulary`/`sponsoredContent` have no DTO | keep as reference |
| `…/AdRevenueModel/Suhamai-v2-Complete/suhamai-v2/backend/Controllers/AdManagementController.cs` | Ad campaign CRUD, analytics, billing, add-funds | NOT IMPLEMENTED (standalone sample) | no `api/v1/ads` route or campaign/billing class | backlog (Phase 5) B8 |
| `…/backend/Services/SponsoredContentService.cs` | Sponsored brands, offers, impression/click tracking | NOT IMPLEMENTED (standalone sample) | no SponsoredBrand/AdImpression/PromotionalOffer type; not in `Program.cs` | backlog (Phase 5) B8 |
| `…/docs/AD_REVENUE_SYSTEM.md` | Ad types, targeting, CPM/CPC pricing, advertiser onboarding | NOT IMPLEMENTED | no ad tables in EF model | backlog (Phase 5) B8 |
| `…/docs/AD-REVENUE-MODEL.md` | Ad revenue model spec | DUPLICATE (of `AdRevenueModel/AD-REVENUE-MODEL.md`) | byte-identical | delete |
| `…/backend/Controllers/EnhancedMedicineController.cs` | Enhanced medicine API: complete/brands/combinations/formulary/sponsored | PARTIAL | `PrescriptionScanController.cs:411` `medicine/{name}/enhanced`; other 5 endpoints absent | keep as reference |
| `…/backend/Controllers/HealthAnalysisController.cs` | Health analysis API: document, patient, interactions, tests, specialists | PARTIAL | real `HealthAnalysisController.cs` has only prescription/{id}, alerts, recommendations | backlog (Phase 5) B2 |
| `…/backend/Controllers/MedicineController.cs` | Medicine info, interactions, alternatives, chat, dosage | IMPLEMENTED | `Controllers/MedicineController.cs` — all six identical endpoints | archive |
| `…/backend/Services/MedicineAnalysisService.cs` | Claude medicine analysis service | IMPLEMENTED | `Services/MedicineAnalysisService.cs` — same 6 public methods; DI `Program.cs:289` | archive |
| `…/backend/Services/HealthAnalysisService.cs` | Multi-document patient health analysis via Claude | PARTIAL | real (421 vs 811 lines): alerts+recommendations only; no document/history/tests/specialists | backlog (Phase 5) B2 |
| `…/backend/Services/EnhancedMedicineService.cs` | Enhanced medicine service | DUPLICATE (of `AdRevenueModel/EnhancedMedicineService.cs`) | byte-identical | delete |
| `…/backend/Program.cs` | DI wiring for analysis + sponsored services | PARTIAL | `Program.cs:281,289,290` register MedicineInfo/MedicineAnalysis/HealthAnalysis; no ISponsoredContentService | archive |
| `…/backend/appsettings.json` | Suhamai API config (contains burned Claude key) | SUPERSEDED | git-ignored; differs from sibling only by the key + `UseOpus` | delete |
| `…/backend/Properties/launchSettings.json` | Local dev launch profile for Suhamai.Api | NOISE | ignored | delete |
| `…/samples/EnhancedMedicine/Program.cs` | Console demo: enhanced medicine + sponsored content | NOT IMPLEMENTED (standalone sample) | **hardcoded burned Claude key** (§2) | archive (scrub key) |
| `…/samples/EnhancedMedicine/EnhancedMedicine.Sample.csproj` | Sample project file | NOISE | 11-line csproj | delete |
| `…/samples/MedicineAnalysis/Program.cs` | Console demo: Claude medicine analysis | NOT IMPLEMENTED (standalone sample) | productionised in `MedicineAnalysisService.cs`; **hardcoded burned key** (§2) | archive (scrub key) |
| `…/samples/MedicineAnalysis/MedicineAnalysis.Sample.csproj` | Sample project file | NOISE | | delete |
| `…/samples/MedicineAnalysis/README.md` | How to run/integrate the medicine analysis sample | SUPERSEDED | integration done | archive |
| `…/samples/sample-paracetamol-enhanced-output.json` | Sample enhanced-medicine JSON | DUPLICATE (of `AdRevenueModel/sample-paracetamol-enhanced-output.json`) | byte-identical | delete |
| `…/flutter/lib/data/models/health/health_analysis_models.dart` | Flutter health analysis models (9 classes) | PARTIAL | `medconnect_app/lib/data/models/health_analysis_models.dart` has 3 classes, imported nowhere | backlog (Phase 5) B1 |
| `…/flutter/lib/data/repositories/health_analysis_repository.dart` | Flutter repo for health-analysis endpoints | NOT IMPLEMENTED (standalone sample) | none | backlog (Phase 5) B1 |
| `…/flutter/lib/providers/health_analysis_provider.dart` | Riverpod/Provider state for health analysis | NOT IMPLEMENTED (standalone sample) | none | backlog (Phase 5) B1 |
| `…/flutter/lib/features/health_analysis/screens/health_analysis_screen.dart` | Health analysis main screen | NOT IMPLEMENTED (standalone sample) | none | backlog (Phase 5) B1 |
| `…/flutter/lib/features/health_analysis/screens/scan_result_screen.dart` | Scan/OCR result screen for health docs | NOT IMPLEMENTED (standalone sample) | nearest: `scanned_prescription_view`, `lab_result_detail` | backlog (Phase 5) B1 |
| `…/flutter/lib/features/health_analysis/widgets/health_analysis_widgets.dart` | Health analysis widget library (911 lines) | NOT IMPLEMENTED (standalone sample) | none | backlog (Phase 5) B1 |
| `…/AdRevenueModel/Suhamai-v2-Complete/suhamai-v2/**` (32 files: backend PrescriptionController, Data/*, ClaudeAiService, GeminiOcrService, csproj, all 24 flutter files, PRD, TODO) | Suhamai v2 backend + flutter shell + PRD/TODO | DUPLICATE (of `docs/legacy-specs/Suhamai-v2-Complete/suhamai-v2/**`) | `diff -rq` no differences | delete |
| `…/backend/obj/**` — 14 files | MSBuild intermediate output | NOISE | ignored | delete |
| `…/backend/.vs/**` — 5 files | Visual Studio IDE state / Copilot indices | NOISE | ignored | delete |
| `…/backend/bin/**` | Empty build output dirs | NOISE | | delete |
| `claudemedanalysissample/**` (repo root, 48 tracked files) | Fourth copy of the AdRevenueModel tree + top-level sample `Program.cs` | DUPLICATE (of `docs/legacy-specs/AdRevenueModel/**`) | tracked since Jan 2026; **two files hold the burned key** (§2) | delete after scrub |

## 7. Table — `docs/legacy-specs/Clinical Decision Support System/`

| File | Feature | STATUS | Evidence | Action |
|---|---|---|---|---|
| `…/ClinicalDecisionSupportService.cs` | Claude CDSS: differential dx, treatment protocol, admission triage | PARTIAL (differently-named equivalents) | `Services/AiDiagnosisService.cs:123` `GetClinicalDecisionSupportSystemPrompt()`, `ClaudeDiagnosisService.cs:137`, `GeminiDiagnosisService.cs:153`, `MedicineAnalysisService.cs:57` | keep as reference |
| `…/ClinicalDecisionSupportController.cs` | 7 clinical endpoints under `api/v1/clinical` | PARTIAL (class never integrated; routes differ) | nearest `Controllers/DiagnosisController.cs`, `MedicineController.cs:71,221` | keep as reference |
| `…/sample-clinical-analysis-output.json` | Golden CDSS JSON response (pneumonia case) | PARTIAL | shape overlaps `Models/MongoDB/DiagnosisDocument.cs:135-300`; sponsored/admission blocks absent | keep as reference |
| `…/Suhamai-v2-Complete/suhamai-v2/backend/Program.cs` | DI: `AddHttpClient<ClinicalDecisionSupportService>` 120s timeout | NOT IMPLEMENTED (standalone sample) | only delta vs AdRevenueModel copy | archive |
| `…/Suhamai-v2-Complete/suhamai-v2/backend/Controllers/ClinicalDecisionSupportController.cs` | CDSS controller (nested copy) | DUPLICATE (of top-level) | byte-identical | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/backend/Services/ClinicalDecisionSupportService.cs` | CDSS service (nested copy) | DUPLICATE (of top-level) | byte-identical | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/samples/sample-clinical-analysis-output.json` | Golden CDSS JSON (nested copy) | DUPLICATE (of top-level) | byte-identical | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/backend/**` (minus 3 CDSS files) — 15 files | Suhamai v2 backend sample | DUPLICATE (of `AdRevenueModel/.../backend/**`) | `diff -rq` clean | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/flutter/**` — 30 files | Flutter v2 sample incl. `health_analysis` | DUPLICATE (of `AdRevenueModel/.../flutter/**`) | `diff -rq` clean | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/samples/**` (minus clinical json) — 6 files | EnhancedMedicine / MedicineAnalysis console samples | DUPLICATE (of `AdRevenueModel/.../samples/**`) | `diff -rq` clean | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/docs/**` — 2 files | Ad revenue model docs | DUPLICATE (of `AdRevenueModel/.../docs/**`) | `diff -rq` clean | delete |
| `…/Suhamai-v2-Complete/suhamai-v2/{PRD-SuhamAI-v2.0.md,TODO.md}` | Suhamai v2 PRD + TODO | DUPLICATE | `diff -rq` clean | delete |

CDSS coverage detail: implemented — differential diagnosis, medicine recommendations with dosing/route/contraindications, lab tests with priority, procedures with specialist referral, red flags, clinical reasoning, follow-up (`DiagnosisDocument.cs:135-300`, `DiagnosisController`, `diagnosis_suggestions_screen.dart`, `diagnosis_comparison_screen.dart`); drug interactions + dosage (`MedicineController.cs:71,221` → `MedicineAnalysisService.CheckDrugInteractionsAsync`, severity minor→contraindicated). **Not** implemented — `GetTreatmentProtocolAsync`, `AssessAdmissionNeedAsync`, phased treatment plan, patient education, all `sponsored*` hooks (→ B7/B8).

## 8. Table — root docs A–M (+ `MedConnect.API/*.md`, `gcpdeploy/`, `medconnect_app/README.md`)

| File | Feature | STATUS | Evidence | Action |
|---|---|---|---|---|
| `AI_ANALYSIS_QUICK_START.md` | AI medicine/health analysis API usage guide | PARTIAL | `MedicineController.cs`, `HealthAnalysisController.cs` exist; doc's `analysis_repository.dart` absent; Flutter never calls these routes | keep as reference |
| `AI_DIAGNOSIS_IMPLEMENTATION_GUIDE.md` | AI diagnosis sessions/versions with Gemini | IMPLEMENTED | `DiagnosisController.cs`, `GeminiDiagnosisService.cs`, `diagnosis_suggestions_screen.dart` | keep as reference |
| `AI_MEDICINE_HEALTH_ANALYSIS_IMPLEMENTATION.md` | Medicine info/interactions/chat + health alerts | PARTIAL | backend routes verified; Flutter `health_analysis_models.dart`/`medicine_analysis_models.dart` orphaned | keep as reference |
| `ANDROID_DEPLOYMENT_GUIDE.md` | Android APK/AAB build + Play Store release | IMPLEMENTED | `android/app/build.gradle.kts` release signingConfig, `android/key.properties` | keep as reference |
| `ANDROID_QUICK_START.md` | Android build command cheatsheet | DUPLICATE (of ANDROID_DEPLOYMENT_GUIDE.md) | condensed | archive |
| `ANDROID_SDK_SETUP.md` | Android SDK/keystore setup | IMPLEMENTED | signing block in `build.gradle.kts`; **contains keystore password** (§2) | keep as reference (scrub) |
| `CLAUDE_API_SETUP.md` | Claude API key config + credit troubleshooting | IMPLEMENTED | `ClaudeAiService.cs`, `appsettings.json` `Claude:ApiKey` | keep as reference |
| `CLAUDE_CREDIT_MONITORING.md` | Token usage tracking endpoints | IMPLEMENTED | `ClaudeUsageController.cs`, `ClaudeUsageMonitorService.cs` | keep as reference |
| `CONSULTATION_IMPLEMENTATION_GUIDE.md` | Consultation upload + OCR + Mongo storage | IMPLEMENTED | `ConsultationsController.cs`, `ConsultationService.cs`, `MongoModels.cs` | keep as reference |
| `DATABASE_MIGRATION_INSTRUCTIONS.md` | SQL Server nullable-column migration for prescriptions | SUPERSEDED | code live (`Models/Prescription.cs`); script SQL Server-only | keep as reference |
| `DEPLOYMENT_GUIDE.md` | Play Store + GCP App Engine/Cloud Run deploy | SUPERSEDED | GCP path; `app.yaml`, `Dockerfile` retained; Railway current | keep as reference (→ deploy/gcp) |
| `DEPLOYMENT_QUICK_REFERENCE.md` | Deploy command cheatsheet | SUPERSEDED | subset of DEPLOYMENT_GUIDE | keep as reference (→ deploy/gcp) |
| `DEPLOYMENT_STATUS.md` | Suham.AI rebrand complete, GCP deploy readiness | SUPERSEDED | branding verified; deploy section GCP-only | archive |
| `DOCTOR_PRESCRIPTION_FEATURES.md` | Doctor prescription scan/view workflow | IMPLEMENTED | `Controllers/Doctor/DoctorPrescriptionsController.cs`, `screens/doctor/prescription/*.dart` | keep as reference |
| `DOCTOR_PRESCRIPTION_IMPLEMENTATION.md` | Doctor prescription architecture | IMPLEMENTED | `Services/Doctor/DoctorPrescriptionService.cs`, `doctor_prescription_repository.dart` | keep as reference |
| `DOCTOR_PRESCRIPTION_QUICK_REFERENCE.md` | Doctor prescription cheatsheet | DUPLICATE (of DOCTOR_PRESCRIPTION_IMPLEMENTATION.md) | | archive |
| `DOTNET_MIGRATION_COMPLETE.md` | Python backend → .NET 8 migration record | IMPLEMENTED (historical) | whole `MedConnect.API/`; Cloud Run section stale | archive |
| `DUAL_MODEL_CDSS_IMPLEMENTATION.md` | Gemini+Claude dual-model diagnosis comparison | IMPLEMENTED | `DiagnosisComparisonController.cs`, `DiagnosisComparisonService.cs`, `ClaudeDiagnosisService.cs`, `diagnosis_comparison_screen.dart` | keep as reference |
| `ENHANCED_MEDICINE_ARCHITECTURE.md` | Enhanced medicine data flow/caching design | IMPLEMENTED | `EnhancedMedicineCacheRepository.cs`, `EnhancedMedicineDTOs.cs`, `EnhancedMedicineCache.cs` | keep as reference |
| `ENHANCED_MEDICINE_FEATURE_IMPLEMENTATION.md` | Enhanced medicine endpoint + detail screen | IMPLEMENTED | `PrescriptionScanController.cs:411`, `enhanced_medicine_detail_screen.dart` | keep as reference |
| `ENHANCED_MEDICINE_IMPLEMENTATION_SUMMARY.md` | Enhanced medicine summary | DUPLICATE (of ENHANCED_MEDICINE_FEATURE_IMPLEMENTATION.md) | | archive |
| `ENHANCED_MEDICINE_QUICK_REFERENCE.md` | Enhanced medicine quick reference | DUPLICATE (of ENHANCED_MEDICINE_FEATURE_IMPLEMENTATION.md) | | archive |
| `FEATURE_UPDATES_v1.0-preview.md` | Footer copyright, version badge, logout | IMPLEMENTED | `app_footer.dart:59`, `app_header.dart:38`, pubspec 1.0.0-preview+1 | archive |
| `FHIR_VALIDATION_GUIDE.md` | Manual FHIR R4 export validation | IMPLEMENTED | `OcrController.cs:745,771,797`; `ExportService.cs` builds Encounter/Observation | keep as reference |
| `FLUTTER_IMPLEMENTATION_SUMMARY.md` | Dec-2025 Flutter v1 snapshot | PARTIAL | `api_service.dart` → now `api_client.dart`; predates doctor/lab/diagnosis screens | archive |
| `FLUTTER_INTEGRATION_GUIDE.md` | Repointing Flutter from Python API to .NET | IMPLEMENTED (historical) | migration long done | archive |
| `FLUTTER_ISSUE_RESOLUTION_SUMMARY.md` | Log of 15 Flutter compile/analyzer fixes | IMPLEMENTED (historical) | | archive |
| `FLUTTER_MULTI_MODEL_INTEGRATION.md` | Model-picker dropdown in medicine info dialog | IMPLEMENTED | `prescription_repository.dart:190,220`, `medicine_info_dialog.dart:24,164` | keep as reference |
| `FLUTTER_PRESCRIPTION_LAB_INTEGRATION.md` | Prescription + lab result scan/list/detail screens | IMPLEMENTED | `lab_result_scan_screen.dart`, `lab_result_list_screen.dart`, `prescription_list_screen.dart`, `lab_result_repository.dart` | keep as reference |
| `FLUTTER_QUICK_REFERENCE.md` | Flutter v1 file map + endpoint cheatsheet | PARTIAL | same staleness as FLUTTER_IMPLEMENTATION_SUMMARY | archive |
| `FLUTTER_TESTING_GUIDE.md` | Manual end-to-end test walkthrough | PARTIAL | flows exist; only placeholder `widget_test.dart` | backlog (Phase 5) B11 |
| `GCP_SETUP_GUIDE.md` | GCP project, Cloud SQL, Vertex, GCS bootstrap | SUPERSEDED | GCP return path | keep as reference (→ deploy/gcp) |
| `IMPLEMENTATION_COMPLETE.md` | Role-based dashboard routing | IMPLEMENTED | `router.dart:62-113`, five dashboards; **misnamed** — rename or fold into ROLE_BASED_DASHBOARD_IMPLEMENTATION | keep as reference |
| `INTERACTIVE_SELECTION_IMPLEMENTATION.md` | Drag-to-select region re-OCR | IMPLEMENTED | `scanned_prescription_view_screen.dart:1482` `SelectionPainter`; `OcrRefinementController.cs` | keep as reference |
| `JWT_AUTHORIZATION_GUIDE.md` | JWT + role-based endpoint auth | PARTIAL | `[Authorize]` on 8 controllers; Ocr/Medicine/AiModels/Provider + minimal APIs unprotected | backlog (Phase 5) B12 |
| `MULTI_MODEL_IMPLEMENTATION_COMPLETE.md` | Tiered model choice for medicine info | IMPLEMENTED | `AiModelsController.cs`, `AiModelConfigService.cs`, `MedicinePromptService.cs`, `GeminiMedicineService.cs` | keep as reference |
| `MULTI_MODEL_IMPLEMENTATION_SUMMARY.md` | Complexity-based OCR model routing | IMPLEMENTED | `ModelSelectionService.cs`, `GeminiOcrService.cs` — **different subsystem** from the above | keep as reference (rename) |
| `MedConnect.API/OCR_IMPROVEMENTS_SUMMARY.md` | OCR prompt refinement + post-processing validation | IMPLEMENTED | `OcrDataValidator.cs`, `OcrCacheService.cs` | keep as reference |
| `MedConnect.API/README.md` | Backend setup, endpoints, Docker/Cloud SQL deploy | PARTIAL | **marks Auth/Consultations "TODO" though complete**; deploy section GCP-only — highest-value doc to correct | keep as reference (fix) |
| `MedConnect.API/README_OCR.md` | Vertex AI Gemini OCR quick start | IMPLEMENTED | `GeminiOcrService.cs:566`; near-dup of VERTEX_AI_INTEGRATION | keep as reference |
| `MedConnect.API/VERTEX_AI_INTEGRATION.md` | Vertex AI Gemini OCR architecture/config | IMPLEMENTED | live path until Phase 2 swaps to API key | keep as reference |
| `gcpdeploy/DEPLOYMENT-GUIDE.md` | App Engine backend + GCS-hosted Flutter web deploy | SUPERSEDED | GCP return path | keep as reference (→ deploy/gcp) |
| `gcpdeploy/QUICK-START.md` | Copy-paste gcloud deploy command list | SUPERSEDED | | keep as reference (→ deploy/gcp) |
| `medconnect_app/README.md` | Flutter app overview and feature list | PARTIAL | claims delivery tracking, nearby-pharmacy maps, WebSocket notifications — none in `lib/` | keep as reference (fix) |

## 9. Table — root docs N–Z

| File | Feature | STATUS | Evidence | Action |
|---|---|---|---|---|
| `MULTI_MODEL_QUICK_REFERENCE.md` | Multi-model AI selection for medicine info API | IMPLEMENTED | `AiModelsController.cs`, `AiModelConfigService.cs` | keep as reference |
| `MULTI_MODEL_STRATEGY_GUIDE.md` | Entropy-based Flash/Pro OCR model auto-selection | IMPLEMENTED | `ModelSelectionService.cs`, `Test-ModelSelection.ps1` | keep as reference |
| `MVP_SETUP_GUIDE.md` | Full MVP setup: FastAPI + Cloud SQL + GCS | SUPERSEDED | no Python backend in repo | keep as reference |
| `NAVIGATION_ARCHITECTURE.md` | Header/breadcrumbs/footer navigation architecture | IMPLEMENTED | `presentation/widgets/{app_header,breadcrumbs,app_footer,app_layout}.dart` | keep as reference |
| `NAVIGATION_QUICK_REFERENCE.md` | AppLayout/Breadcrumb usage cookbook | IMPLEMENTED | `AppLayout` used in 15 files | keep as reference |
| `NAVIGATION_SYSTEM_IMPLEMENTATION.md` | Navigation widget set implementation summary | IMPLEMENTED | same widgets | keep as reference |
| `NEW_CONTROLLERS_IMPLEMENTATION.md` | Auth/Patients/Consultations/Prescriptions REST controllers | PARTIAL | controllers exist; doc says SHA256 hashing but code uses BCrypt (`AuthController.cs:428`) | keep as reference |
| `OCR_ADVANCED_FEATURES_SUMMARY.md` | OCR caching, batch, multi-model, PDF/FHIR export | PARTIAL | `OcrCacheService.cs`, `OcrController.cs`; **PDF export = stub** (`ExportService.cs:25`) | keep as reference |
| `OCR_TESTING_GUIDE.md` | Manual curl tests for OCR cache/batch/export | PARTIAL | PDF export tests will fail | keep as reference |
| `PHASE_2_IMPLEMENTATION_SUMMARY.md` | Prescription scan + MongoDB + medicine AI + chatbot | IMPLEMENTED | `PrescriptionScanController.cs`, `PrescriptionDocument.cs` (ChatHistoryDocument), `medicine_chat_screen.dart` | keep as reference |
| `PHONE_TESTING_GUIDE.md` | Android USB debugging / flutter run | IMPLEMENTED | `Android-Deploy.ps1` | keep as reference |
| `PRESCRIPTION_LAB_IMPLEMENTATION.md` | Prescription + lab-result OCR services and endpoints | IMPLEMENTED | `PrescriptionService.cs`, `LabResultService.cs`, minimal APIs `Program.cs:410,490` | keep as reference |
| `PRESCRIPTION_LAB_QUICK_REFERENCE.md` | Same — endpoint/response reference | DUPLICATE (of PRESCRIPTION_LAB_IMPLEMENTATION.md) | | archive |
| `PRESCRIPTION_LAB_QUICK_START.md` | Same — setup steps (GCS, Cloud SQL, Vertex) | DUPLICATE; setup half SUPERSEDED | references `fordotnetcore/` dir | archive |
| `PRESCRIPTION_SCAN_ENHANCEMENT_SUMMARY.md` | Zoom/pan + region-select AI refinement | IMPLEMENTED | `scanned_prescription_view_screen.dart` (InteractiveViewer, SelectionPainter), `OcrRefinementController.cs` | keep as reference |
| `PRESCRIPTION_SCAN_QUICK_GUIDE.md` | Same — end-user how-to | DUPLICATE (of PRESCRIPTION_SCAN_ENHANCEMENT_SUMMARY.md) | | archive |
| `PRODUCTION_DEPLOYMENT_STATUS.md` | Cloud Run + Cloud SQL production testing status | SUPERSEDED | Railway now; retains GCP sizing/IAM detail | keep as reference (→ deploy/gcp) |
| `PROJECT_SUMMARY.md` | Whole-MVP summary of FastAPI/Python architecture | SUPERSEDED | describes `backend/app/routes/*.py` — none exist | archive |
| `PROVIDER_IMPLEMENTATION_SUMMARY.md` | Provider registration, Dapper repos, Claude AI, OTP | PARTIAL | `ProviderController.cs`, `ProviderRepository.cs`, `CommonRepositories.cs`; `OtpService.cs` unwired | keep as reference |
| `PROVIDER_PRESCRIPTION_UPDATE_SUMMARY.md` | ProviderPrescription + JsonDocs OCR-raw storage | IMPLEMENTED | `Models/ProviderPrescription.cs`, `MedConnectDbContext.cs` (JsonDocs), `PrescriptionScanService.cs` | keep as reference |
| `PROVIDER_PRESCRIPTION_WORKFLOW.md` | SQL-first patient check/create then MongoDB linking | IMPLEMENTED | `PrescriptionScanService.ProcessProviderScanAsync`; `PrescriptionScanController.cs:38` | keep as reference |
| `PROVIDER_REGISTRATION_API.md` | Public provider (doctor/pharmacy/lab) registration API | PARTIAL | `AuthController` register creates Doctor/Patient/Pharmacy only; DTO has PharmacyName only — no labName/city/pincode/lat-long | backlog (Phase 5) B4 |
| `PROVIDER_SETUP_COMPLETE.md` | Provider infra deployment sign-off | DUPLICATE (of PROVIDER_IMPLEMENTATION_SUMMARY.md) | | archive |
| `QUICK_START.md` | 3-step start: setup-gcp.ps1, Cloud SQL Proxy, FastAPI | SUPERSEDED | Python backend absent | archive |
| `QUICK_START_ROLE_DASHBOARDS.md` | Test credentials for role dashboards | IMPLEMENTED | `router.dart:62-108`, `lab_dashboard_screen.dart`, `User.cs` UserRole | keep as reference |
| `REBRANDING_SUMMARY.md` | MedConnect → Suham.AI rename, colors, icons | IMPLEMENTED | `pubspec.yaml` `name: suhamai`, `theme.dart:6-11` | keep as reference |
| `ROLE_BASED_AUTHENTICATION_TESTING.md` | Manual test steps for role-based auth/redirects | DUPLICATE (of QUICK_START_ROLE_DASHBOARDS.md) | | archive |
| `ROLE_BASED_DASHBOARD_IMPLEMENTATION.md` | Admin/Lab roles + lab dashboard + router redirects | IMPLEMENTED | `User.cs` UserRole, `lab_dashboard_screen.dart`, `router.dart:108` | keep as reference |
| `SETUP_GUIDE.md` | Dev setup for Python/FastAPI + PostGIS + GCP | SUPERSEDED | Python absent; **Postgres/PostGIS steps useful for Phase 1** | keep as reference |
| `SETUP_STATUS.md` | Dec 2025 GCP/backend status snapshot | SUPERSEDED | **plaintext Mongo Atlas credential** (§2) | archive (scrub) |
| `SQLSERVER_MIGRATION_GUIDE.md` | Postgres → SQL Server migration | SUPERSEDED | direction reversed (Phase 1); useful reverse-map; **plaintext DB password** (§2) | keep as reference (scrub) |
| `SQLSERVER_QUICKSTART.md` | SQL Server proxy + migration quickstart | SUPERSEDED / DUPLICATE (of SQLSERVER_MIGRATION_GUIDE.md) | Cloud SQL proxy path retired | archive |
| `VISUAL_GUIDE_v1.0-preview.md` | ASCII mockups of splash/login/dashboard v1.0-preview | IMPLEMENTED | `splash_screen.dart`, `login_screen.dart`, `dashboard_screen.dart` | keep as reference |
| `WEB_APP_DEPLOYED.md` | Flutter web on GCS bucket + Cloud Run API | SUPERSEDED | retired hosting path | archive |

---

## 10. Method

Five parallel read-only exploration passes (one per bucket), each with the same codebase map and output contract; duplicates established with `diff -rq` / md5 across the four `Suhamai-v2-Complete` copies; every IMPLEMENTED/PARTIAL claim cites a real path. Root-doc rows were cross-checked against `PROJECT_STATUS.md` §9. Nothing was modified.
