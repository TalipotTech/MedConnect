# MedConnect / Suham.AI — Project Status & Handoff Document

**Generated**: August 15, 2026
**Purpose**: Complete project snapshot to resume development after a ~7-month gap (last commit: **January 13, 2026**; last file activity: **January 21, 2026**). Written to be shared with any AI chat agent or new developer as full context.

---

## 1. What This Project Is

**MedConnect (branded Suham.AI)** is an AI-powered medical practice management platform:

- **Backend**: .NET 8.0 REST API (`MedConnect.API/`) — JWT auth, EF Core + Dapper, Serilog
- **Frontend**: Flutter app (`medconnect_app/`, package name `suhamai`, v1.0.0-preview+1) — iOS/Android/Web (PWA), Riverpod + GoRouter + Dio
- **Databases (hybrid)**: SQL Server on GCP Cloud SQL (structured: users, patients, prescriptions, providers, consultations) + MongoDB Atlas (documents: prescription scans, medicine cache, chat sessions, diagnosis docs)
- **AI**: Google Vertex AI Gemini (`gemini-2.5-flash` / `gemini-2.5-pro`) for OCR + Anthropic Claude (Haiku/Sonnet/Opus, direct HTTP to `api.anthropic.com`) for medicine info, diagnosis, chatbot, health analysis
- **Hosting**: Google App Engine (project `booming-being-472504-s5`, us-central1) — two services: `suhamai-api` (Flex, custom Docker) and `suhamai-web` (Standard python311, static files)
- **Roles**: Admin, Doctor, Patient, Pharmacy, Lab, DeliveryAgent (enum exists; Lab/DeliveryAgent not yet enforced in any `[Authorize]` attribute)

The primary architecture reference is [.github/copilot-instructions.md](.github/copilot-instructions.md) (written Jan 21, 2026 — the last work done on the project; **currently untracked in git**).

---

## 2. Development Timeline (from git history)

| Period | Work |
|---|---|
| ~Nov–Dec 2025 | GCP deployment, PostgreSQL → **SQL Server migration** (Cloud SQL + data migration tool), prescription/lab integration, Android deploy setup |
| Dec 18, 2025 | First production-testing deployment (early docs mention Cloud Run + GCS bucket hosting — **superseded** by App Engine, see §5) |
| Late Dec 2025 | PWA custom service worker + cache-control battle (`sw.js`, `Force-Deploy-Web.ps1`) |
| Jan 8–9, 2026 | Multi-model AI support (Claude Haiku/Sonnet/Opus + Gemini selection), provider code field, Claude credit monitoring |
| Jan 10, 2026 | Prescription scan OCR enhancement + interactive region refinement |
| Jan 11, 2026 | Role-based dashboards (Admin/Doctor/Pharmacy/Lab/Patient), provider registration API |
| **Jan 13, 2026** | **Last commit `36927fa`**: Doctor prescription workflow (separate doctor-specific scan/view using role-based folders `Controllers/Doctor`, `Services/Doctor`) |
| Jan 18–21, 2026 | **Uncommitted work** (still in working tree — see §3): auth hardening, CORS rewrite for App Engine, tolerant JSON converters, static-folder layout fix, copilot instructions |
| Jan 21, 2026 → Aug 2026 | **Development gap — nothing since** |

---

## 3. ⚠️ Uncommitted Work In The Working Tree (resume point #1)

The working tree has **unfinished, uncommitted changes from Jan 18–21, 2026**. Nothing is staged. This is where development stopped.

### 3a. Modified backend files (+636/−60 lines)

**[MedConnect.API/Controllers/AuthController.cs](MedConnect.API/Controllers/AuthController.cs)** — auth hardening:
- Refresh tokens changed from opaque random bytes to **signed JWTs** (with `tokenType: "refresh"` claim); all 3 call sites updated
- `/api/auth/refresh` now **validates** the token signature (previously it only parsed it — no signature check!)
- Access tokens now carry role-specific claims: `DoctorId` / `PatientId` / `PharmacyId` / `LabId`
- `GET /profile` returns richer `ProfileDetails` (anonymous object — dropped the typed `UserInfo` DTO contract)
- **Known remaining gaps**: refresh tokens are stateless (no server-side store, rotation, or revocation); the refresh endpoint does not verify `tokenType == "refresh"`; refresh tokens are signed with the same key/issuer/audience as access tokens so one could pass bearer validation on API endpoints

**[MedConnect.API/Program.cs](MedConnect.API/Program.cs)** — CORS rewritten for App Engine Flex:
- The built-in `"MobileApp"` CORS policy is now **dead code** — `app.UseCors` is commented out because "App Engine Flexible strips the Origin header"
- Replaced with hand-rolled middleware: `ResolveAllowedOrigin()` allowlist (localhost, appspot hostnames, suhamai.com variants; **defaults to `https://app.suhamai.com` when Origin is missing/unknown**) + a catch-all `OPTIONS` route returning 204
- Sets `Access-Control-Allow-Credentials: true` on all responses

**[MedConnect.API/DTOs/EnhancedMedicineDTOs.cs](MedConnect.API/DTOs/EnhancedMedicineDTOs.cs)** (+440 lines):
- Six new `Flexible*Converter` System.Text.Json converters (Pregnancy/Lactation/Pediatric/Geriatric/Storage/Overdose info) — defensive handling for when Claude returns a plain string where an object is expected. Purely additive.

**[MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs](MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs)**:
- GCS upload folders consolidated: `"doctor-prescriptions"` and `"doctor-refinements"` → `"prescriptions"` (matches pharmacy/patient flow). Any old doctor-refinement URLs still point to the old prefix.

**[MedConnect.API/app.yaml](MedConnect.API/app.yaml)**:
- Added a `handlers:` block (`url: /.*`, `script: auto`, `secure: always`) so OPTIONS preflight requests reach the app

### 3b. Untracked files (new, never committed)

- `.github/copilot-instructions.md` — the best architecture doc in the repo
- `MedConnect.API/.gcloudignore`, `MedConnect.API/nginx.conf`, `MedConnect.API/iam-policy.yaml`
- `dispatch.yaml` (repo root) — domain routing (see §5)
- `medconnect_app/static/*` — the **corrected** Flutter web deploy layout
- `repopack-output.txt` — generated repo dump (should be gitignored)

### 3c. The `static/` folder migration (mid-flight)

Git shows ~30 files **deleted** under `medconnect_app/static/web/` and the same content **untracked** at `medconnect_app/static/` (top level). Explanation: `static/` is the App Engine deploy root (copied from `build/web` by `Force-Deploy-Web.ps1`); a previous copy had landed one level too deep (`static/web/...`). The **current on-disk layout is correct** — `medconnect_app/app.yaml` handlers reference `static/index.html` etc. **Committing the working tree as-is resolves this** (deletes stale nested tree, adds correct top-level files).

### 3d. Suggested first actions on resume

1. Review the diffs above (`git diff` on the 5 modified files), then commit in logical chunks (auth hardening / CORS / DTO converters / static relocation / deploy configs).
2. Add `repopack-output.txt` and `medconnect_app/deployed_*.js`-style debug leftovers to `.gitignore` or delete them (~28 MB of stale built JS: `current_deployed.js`, `final_deployed.js`, `version_*.js`, etc.).
3. **Address the security items in §7 before any new deployment.**

---

## 4. Architecture Reference

### 4a. Backend (MedConnect.API)

**Controllers** (16 + minimal-API endpoints in Program.cs):

| Controller | Route | Purpose |
|---|---|---|
| AuthController | `api/Auth` | register, login, refresh, profile (JWT + BCrypt) |
| PatientsController | `api/Patients` | CRUD, search, consultations per patient |
| ConsultationsController | `api/Consultations` | image upload → OCR, CRUD, search, stats, history |
| PrescriptionsController | `api/Prescriptions` | create, share to pharmacy, status updates, refine |
| Doctor/DoctorPrescriptionsController | `api/doctor/prescriptions` | doctor-specific scan / my-scans / refine / enhanced medicine |
| PrescriptionScanController | `api/v1/prescription-scans` | provider-scan, patient-scan, share, medicine info/versions/compare, chat |
| OcrController | `api/Ocr` | single/batch OCR (consultation, lab-result, prescription), PDF/FHIR export |
| OcrRefinementController | `api/OcrRefinement` | full refinement (Gemini Pro), region extraction (crop → Gemini Flash) |
| DiagnosisController | `api/Diagnosis` | diagnosis sessions & versions (Doctor role) |
| DiagnosisComparisonController | `api/diagnosis-comparison` | dual-model Gemini vs Claude consensus |
| MedicineController | `api/Medicine` | info, interactions, alternatives, analyze-prescription, chat, dosage |
| HealthAnalysisController | `api/HealthAnalysis` | insights, alerts, recommendations (Claude) |
| AiModelsController | `api/AiModels` | model catalog / selection |
| ClaudeUsageController | `api/ClaudeUsage` | token/cost monitoring (Admin) |
| ProviderController | `api/v1/providers` | multi-role provider registration, dashboard, nearby (spatial) |
| ImagesController | `api/Images` | proxies GCS objects (bucket `medconnect-images-dev`) |

⚠️ Program.cs (lines ~399–570) also maps **unauthenticated minimal-API endpoints** (`/api/v1/prescriptions/scan`, `/api/v1/patients/search`, `/api/v1/lab-results/scan`, etc.) that duplicate controller functionality — a security/tech-debt item.

**Services**: ~30 services in `Services/` — OCR (GeminiOcrService, OcrCacheService, ModelSelectionService), Claude AI (ClaudeAiService, MedicineInfoService `claude-sonnet-4`, MedicineAnalysisService & HealthAnalysisService `claude-opus-4`, AiDiagnosisService, ClaudeUsageMonitorService), diagnosis (DiagnosisService, DiagnosisComparisonService, GeminiDiagnosisService — registered as `IAiDiagnosisService`), domain CRUD, CloudStorageService, OtpService (Twilio), ExportService (**PDF export is a stub — TODO**), plus `Services/Doctor/DoctorPrescriptionService`. Dapper repositories in `Repositories/` (Provider, Otp, PrescriptionRef, AuditLog, medicine caches).

**Data model**: EF Core `Data/MedConnectDbContext.cs` (snake_case tables): Users, Doctors, Patients, Consultations, Prescriptions, Pharmacies, Labs, LabResults, Providers, ProviderPatientLinks, PrescriptionRefs, OtpVerifications, AuditLogs, ProviderPrescriptions, DiagnosisSessions, DiagnosisVersions, Deliveries/DeliveryAgents/DataAccessGrants, JsonDocuments. MongoDB documents in `Models/MongoDB/` (PrescriptionDocument, DiagnosisDocument, DiagnosisComparisonDocument, EnhancedMedicineCache, BasicMedicineCache). Migrations up to `AddProviderCodeField`.

**Prescription scan pipeline**: image → GCS upload → Gemini OCR → structured `PrescriptionDocument` in Mongo → Claude enhanced-medicine enrichment (versioned cache, `medicine/{name}/versions`, `medicine/compare`) → optional Gemini Pro refinement (whole or region).

### 4b. Frontend (medconnect_app)

- **State**: Riverpod (`core/providers/auth_provider.dart`, `patient_provider.dart`). `provider`, `http`, `shared_preferences`, `geolocator`, `google_maps_flutter`, `retrofit` are declared in pubspec but **unused**.
- **Routing**: GoRouter in [lib/config/router.dart](medconnect_app/lib/config/router.dart) — flat table, async `redirect` does role-based dispatch: admin→`/dashboard`, doctor→`/doctor-dashboard`, pharmacy→`/pharmacy-dashboard`, lab→`/lab-dashboard`, patient→`/patient-dashboard`. `errorBuilder` falls back to LoginScreen (masks broken routes).
- **API**: Dio singleton in [lib/core/network/api_client.dart](medconnect_app/lib/core/network/api_client.dart); tokens in `flutter_secure_storage` (`access_token`, `refresh_token`, `user_data`); 401 → auto-refresh → replay; long timeouts for OCR (upload 5 min).
- **Base URL**: [lib/core/constants/api_constants.dart:8](medconnect_app/lib/core/constants/api_constants.dart) — web release → `https://suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com/api` (**`https://api.suhamai.com/api` is commented out on the same line** — decide whether the custom domain works and switch); everything else → `http://127.0.0.1:5000/api`. Note: **no Android-emulator (`10.0.2.2`) branch exists**. `lib/config/api_config.dart` is a dead duplicate.
- **Working screens**: login (with Quick Login test panel), all 5 role dashboards, patient create/select/list, consultation capture/detail/history, diagnosis suggestions + dual-model comparison, prescription scan/list/detail/scanned-view, doctor prescription scan/view, enhanced medicine detail, medicine chat, lab result scan/list/detail, pharmacy prescription list, provider & patient scan screens.
- **PWA**: custom `web/sw.js` (nukes all caches on every activation, network-first JS) **plus** Flutter's own service worker are both registered — two SWs on one scope, offline effectively disabled; `app.yaml` forces `no-store` on all assets (multi-MB re-download per visit). `PwaUpdateService.initialize()` is commented out ("Causing errors"). This whole area was a cache-staleness firefight and deserves a redesign (hashed filenames).

### 4c. Known frontend loose ends

- Dangling routes: `/doctor/dashboard` (splash + old login navigate there; real route is `/doctor-dashboard`), `/doctor/patients/search` (Lab dashboard buttons), `/register` (no route; `register_screen.dart` is orphaned)
- Route-level fake auth: `PatientScanScreen(patientId: 1, token: '')`, `MedicineChatScreen(userId: 1, token: '')`, provider scan defaults to `provider-mvp`
- Doctor stub screens ("Coming Soon", unrouted): new_consultation, patient_detail, patient_search, prescription
- "Coming soon" snackbars: patient dashboard (My Prescriptions / Lab Results / Consultations), lab dashboard (Lab Tests / Recent Results)
- Duplicate screens: two login screens, two medicine chat screens; `lib/screens/` folder parallel to `presentation/screens/`
- Tests: only a placeholder `widget_test.dart` (`1+1==2`)
- **Add-patient → list looks broken (by design, verified live 2026-08-20)**: `POST /api/patients` succeeds, but the list screen calls `GET /api/patients/search`, which returns only patients having ≥1 consultation with the logged-in doctor (`PatientsController.cs:134` — privacy scoping). A just-added patient is invisible until the prescription-scan flow creates a consultation; on a fresh DB the list is always empty. Fix candidates (Phase 5): navigate to patient detail after create (no filter on `GET /patients/{id}`), or add `CreatedByUserId` to Patients and include own-created patients in search (schema change — fold into Phase 1 if chosen early)

---

## 5. Deployment (current state)

**No CI/CD exists** — `.github/` has no workflows. All deployment is manual PowerShell from a workstation.

### Topology

```
GCP project: booming-being-472504-s5  (us-central1)   ← shared with unrelated Ensate apps
├── suhamai-api  (App Engine FLEX, custom Docker, .NET 8)
│     domain: api.suhamai.com   direct: suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com
│     min 1 / max 3 instances, 1 CPU / 1 GB, health checks on /health
│     └─ Cloud SQL SQL Server (instance medconnect-sqlserver-db) via in-container cloud_sql_proxy :1433
│     └─ MongoDB Atlas (external)
├── suhamai-web  (App Engine STANDARD python311, F1, pure static handlers over medconnect_app/static/)
│     domain: app.suhamai.com   direct: suhamai-web-dot-booming-being-472504-s5.el.r.appspot.com
└── default, tutorials  ← unrelated (exams/pro/tutor.ensate.in), routed by dispatch.yaml
```

`dispatch.yaml` (repo root, untracked) maps the domains; deploy it with `gcloud app deploy dispatch.yaml`.

### Deploy commands

| What | How |
|---|---|
| Backend API | `.\Deploy-MedConnect.ps1` (→ `gcloud app deploy app.yaml` in MedConnect.API) |
| Flutter web | `.\Deploy-Flutter-Production.ps1` (rewrites api_constants.dart → builds → deploys → restores) or `.\Force-Deploy-Web.ps1` (cache-busting: rebuild static/, timestamped version, prune old versions) |
| Android | `.\Android-Deploy.ps1 -Action build-apk|build-aab` (package `com.suhamai.healthcare`; keystore at `android/app/keystore/suhamai-release.keystore`) |

Note: `Deploy-Flutter-Production.ps1`'s embedded fallback app.yaml says `service: default` which conflicts with the checked-in `service: suhamai-web`; `Force-Deploy-Web.ps1` and `Android-Deploy.ps1` contain hardcoded absolute paths to the original author's machine.

**Superseded/stale artifacts to ignore**: Dec 2025 docs describing Cloud Run + GCS-bucket hosting (`PRODUCTION_DEPLOYMENT_STATUS.md`, `WEB_APP_DEPLOYED.md`), `setup-gcp.ps1` (creates PostgreSQL in asia-south1 — pre-SQL-Server-migration), `iam-policy.yaml` (Cloud Run leftover), possibly `MedConnect.API/nginx.conf` (proxies to `app:8081` but the container listens on 8080; likely inert).

### Production config mechanism

There is **no appsettings.Production.json**. Production config = `appsettings.json` + env-var overrides from `app.yaml` (`Section__Key` convention). Overridden in app.yaml: `Database__*`, `GCP__ProjectId/Location/UseApplicationDefaultCredentials`, `VertexAI__Model`, `ConnectionStrings__MongoDB`, `Jwt__*`. **Not overridden (runs on committed defaults!): `Claude:ApiKey`, `GCP:BucketName` (stays `medconnect-images-dev` in prod — likely misconfiguration), `CORS:AllowedOrigins`, Serilog, FileUpload.**

---

## 6. Local Development

```powershell
# Terminal 1 — Cloud SQL proxy (REQUIRED, backend won't connect without it)
.\Start-SqlServerProxy.ps1

# Terminal 2 — API (Swagger at http://localhost:5000/swagger)
cd MedConnect.API
dotnet run

# Terminal 3 — Flutter web
cd medconnect_app
flutter pub get
flutter run -d chrome
```

Migrations: `dotnet ef migrations add <Name>` / `dotnet ef database update`. Codegen: `flutter pub run build_runner build --delete-conflicting-outputs`.

**Seeded test users** (also in the app's "Quick Login (Testing)" panel):

| Role | Phone | Password | Dashboard |
|---|---|---|---|
| Admin | +919900000001 | AdminTest@123 | /dashboard |
| Doctor | 9876543210 | Doctor@123 | /doctor-dashboard |
| Pharmacy | 9876543212 | Pharmacy@123 | /pharmacy-dashboard |
| Lab | +918800000001 | LabTest@123 | /lab-dashboard |
| Patient | 9876543211 | Patient@123 | /patient-dashboard |

---

## 7. 🔴 Security Issues (fix before resuming feature work)

1. **Live secrets committed to git in plaintext** — treat all as compromised, **rotate them**, then move to Secret Manager (API already references `Google.Cloud.SecretManager.V1`; removing from the working tree is not enough, they live in git history):
   - `MedConnect.API/app.yaml`: `Database__Password`, `ConnectionStrings__MongoDB` (credentials embedded in the SRV URI), `Jwt__SecretKey`
   - `MedConnect.API/appsettings.json`: SQL Server password, the same MongoDB URI, JWT key, and a **real Anthropic API key** (`Claude:ApiKey`) that also ships into the deployed image (not excluded by `.gcloudignore`)
   - Root scratch file `settingsforproj`: MongoDB URI with credentials again
   - `setup-gcp.ps1`: hardcoded DB passwords
2. **Unauthenticated minimal-API endpoints** in Program.cs duplicating prescription/patient/lab endpoints (no `[Authorize]` equivalent)
3. **Controllers without authorization attributes**: AiModelsController, DiagnosisComparisonController, OcrRefinementController, ImagesController
4. **Refresh-token design**: stateless, no revocation, same signing key/audience as access tokens, `tokenType` claim not verified on refresh
5. **`iam-policy.yaml`** binds `allUsers` → `roles/run.invoker` (public invocation; Cloud Run leftover but dangerous if applied)
6. **Public GCS bucket** (`make-bucket-public.ps1`, CORS `origin: ["*"]`) holding prescription/consultation images — problematic for a HIPAA-oriented app
7. JWT signing key's literal text says it must be changed before production — it wasn't

---

## 8. TODO Backlog

### From code comments (backend)
- [Program.cs:102](MedConnect.API/Program.cs) — Vertex AI Prediction Client DI registration
- [Services/ExportService.cs:25](MedConnect.API/Services/ExportService.cs) — PDF export stub (QuestPDF/iTextSharp); FHIR/PDF endpoints in OcrController depend on it
- Program.cs:118 — service-account-key auth path for Cloud Storage throws `NotImplementedException`

### From code comments (Flutter)
- patient_repository.dart:65,77 — patient medical-info endpoints (backend missing, methods commented out)
- prescription_detail_screen.dart:65,274 — share-with-pharmacy flow + pharmacy selection
- patient_list_screen.dart:161 — edit-patient navigation
- diagnosis_suggestions_screen.dart:971 — prescription creation from diagnosis suggestions
- consultation_repository.dart:30 — replace print with logger; widget_test.dart — real tests

### Feature gaps (from docs + stubs)
- OTP auth endpoints (send-otp/verify-otp) — OtpService + Twilio exist but Twilio config is placeholder; no auth endpoints wired
- Provider license upload to GCS + admin verification workflow
- Admin analytics dashboard
- Lab role: fix dashboard navigation targets, wire Lab Tests / Recent Results
- Patient: My Prescriptions / Lab Results / Consultations views
- Registration flow (`/register` route + orphaned register_screen.dart)
- Push notifications (Firebase), SMS notifications, offline mode
- Android release: keystore ready; APK/AAB build was blocked on Android SDK setup on the dev machine
- **Multi-model AI diagnosis (advanced feature, later — requested 2026-12-20)**: run the consultation AI summary / diagnosis on several models (Gemini today; add OpenAI, Claude, …) side by side, compare their diagnoses and further-treatment suggestions, and show agreement / an accuracy view to reach a combined suggestion. Starting points: `ConsultationSummaryService` (the summary at the top of a consultation, Gemini Flash), the existing Gemini-vs-Claude diagnosis comparison (`DiagnosisComparisonService`, `ClaudeDiagnosisService`, `diagnosis_comparison_screen.dart`), and the model layer (`ModelSelectionService` / `AiModelsController`) — every provider call stays in the API. Needs an OpenAI key in config, per-model cost tracking, and a way to measure accuracy (doctor's confirmed diagnosis as ground truth).
- **WhatsApp health alerts to patients (later — requested 2026-12-20)**: send the patient the "Message for the patient" from the health-state analysis on the doctor's patient dashboard (`PatientHealthStateDocument.State.PatientMessage`, made by `ConsultationSummaryService.GeneratePatientStateAsync`), so a patient who replies books another consultation with that doctor (the business goal). The text is already written for WhatsApp (no name, no doses, plain English); today the doctor can only copy it. Needs: WhatsApp Business API provider (Meta Cloud API or a BSP such as Gupshup/Interakt) and an approved message template, patient opt-in/consent recorded per patient (DPDP Act), the doctor approving each message before it goes, delivery/reply tracking, and a reply → appointment flow. Send from the API only (keys in config), never from the app. Malayalam versions of the message are a likely follow-on.
- suhamai.com marketing website (React → Vercel) + DNS
- Decide on `api.suhamai.com` custom domain vs appspot URL (currently the appspot URL ships in the app)

### Tech debt
- Commit or clean the Jan 18–21 working tree (§3)
- PWA/service-worker redesign (two SWs, `no-store` on everything, disabled PwaUpdateService)
- Remove dead code: `api_config.dart`, duplicate login/medicine-chat screens, unused models/widgets, unused pub deps, ~28 MB deployed-JS debug leftovers
- Consolidate `lib/screens/` into `presentation/screens/`
- Route-level fake auth values (patientId: 1, empty tokens)
- Re-run `flutter analyze` (stale `analyze_output.txt` from Dec 15 lists 19 issues, some already fixed)
- Legacy `gemini-1.5-pro` references in MongoModels.cs, ConsultationService.cs, DiagnosisService.cs
- Old doctor-refinement image URLs point at pre-consolidation GCS folder

---

## 9. Key Documentation Index (repo already has ~80 md files)

Most useful, newest first:

| Doc | Covers |
|---|---|
| [.github/copilot-instructions.md](.github/copilot-instructions.md) | **Best overall architecture + conventions reference (Jan 21, 2026)** |
| DOCTOR_PRESCRIPTION_IMPLEMENTATION.md / _FEATURES / _QUICK_REFERENCE | Last committed feature (doctor scan workflow) |
| ROLE_BASED_DASHBOARD_IMPLEMENTATION.md, IMPLEMENTATION_COMPLETE.md | Role dashboards + test users |
| MULTI_MODEL_IMPLEMENTATION_COMPLETE.md, MULTI_MODEL_QUICK_REFERENCE.md | Claude/Gemini model selection |
| PRESCRIPTION_SCAN_ENHANCEMENT_SUMMARY.md, INTERACTIVE_SELECTION_IMPLEMENTATION.md | OCR + region refinement |
| ENHANCED_MEDICINE_ARCHITECTURE.md | Claude enhanced-medicine cache design |
| SQLSERVER_MIGRATION_GUIDE.md | PostgreSQL → SQL Server migration |
| DEPLOYMENT_QUICK_REFERENCE.md, gcpdeploy/DEPLOYMENT-GUIDE.md | Deploy commands |
| PhasesImp/TODO.md, PhasesImp/PRD-SuhamAI-v2.0.md | Original v2.0 roadmap (partially stale — auth/dashboards now done) |
| JWT_AUTHORIZATION_GUIDE.md, ROLE_BASED_AUTHENTICATION_TESTING.md | Auth testing |

Stale/superseded: PRODUCTION_DEPLOYMENT_STATUS.md, WEB_APP_DEPLOYED.md (Cloud Run/GCS era), SETUP_STATUS.md, DOTNET_MIGRATION_COMPLETE.md (historical).

---

## 10. Recommended Resume Plan

1. **Secure**: rotate DB password, MongoDB credentials, JWT key, Claude API key; wire Secret Manager; remove secrets from app.yaml/appsettings.json going forward
2. **Commit**: review + commit the Jan 18–21 working tree in logical chunks; add `.gitignore` entries for build artifacts/debug leftovers
3. **Verify**: start Cloud SQL proxy + API + Flutter locally; log in with each test role; run `flutter analyze` and `dotnet build`
4. **Harden**: remove/authorize the unauthenticated minimal-API endpoints; finish refresh-token design (store + rotation + tokenType check)
5. **Decide**: api.suhamai.com custom domain vs appspot URL; production GCS bucket (`suhamai-images` vs `medconnect-images-dev`)
6. **Then** resume the feature backlog (§8) — the nearest in-flight features were doctor prescription workflow polish, lab role completion, and patient-facing views
