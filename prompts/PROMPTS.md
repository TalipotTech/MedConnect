# Claude Code Prompts — MedConnect restart

Copy-paste these one at a time into Claude Code (desktop), in order, from the repo root.
Each prompt is self-contained; don't feed the next until the current one's verification passes.
Before Prompt 0: copy `CLAUDE.md`, `AGENTS.md`, and the `docs/` files from this kit into the repo root.

---

## Prompt 0 — Orientation & setup (no code changes)

```
Read CLAUDE.md, AGENTS.md, docs/MIGRATION_PLAN.md, PROJECT_STATUS.md and
.github/copilot-instructions.md. Then explore the repository structure
(MedConnect.API and medconnect_app) without modifying anything.

Produce docs/RUNBOOK.md containing:
1. Exact current steps to build and run the API and the Flutter web app locally
2. Every place configuration/secrets are read from (appsettings.json, app.yaml
   env overrides, hardcoded values), as a table: key → where read → current source
3. A list of anything referenced but missing on a fresh machine (Cloud SQL proxy,
   GCS credentials, Twilio, etc.) and what Phase each blocker is resolved in
4. Confirmation of which git branch/commit we're on and a summary of the
   uncommitted Jan 18–21 working-tree changes (git status + git diff --stat)

Also create docs/DECISIONS.md with a first entry recording the restart decisions:
Postgres migration, Gemini API-key mode, Railway deployment, GCP artifacts preserved
under deploy/gcp/. Do not commit anything yet; show me RUNBOOK.md when done.
```

**Verify:** RUNBOOK.md is accurate; you understand what's about to run.

---

## Prompt 0.5 — Commit the old working tree first (safety)

```
The working tree has uncommitted changes from Jan 18–21, 2026 (described in
PROJECT_STATUS.md §3). Before any new work, commit them in logical chunks so we
have a clean baseline:

1. git add -A on the static/ folder relocation (deleted medconnect_app/static/web/*
   + new medconnect_app/static/*) — commit "Fix Flutter web deploy layout (static/ root)"
2. AuthController.cs changes — commit "Auth hardening: signed refresh JWTs, role claims"
3. Program.cs CORS + app.yaml handlers — commit "App Engine CORS workaround + handlers"
4. EnhancedMedicineDTOs.cs converters — commit "Tolerant JSON converters for Claude responses"
5. DoctorPrescriptionService.cs folder consolidation — commit "Consolidate GCS prescription folders"
6. New untracked configs (.github/copilot-instructions.md, .gcloudignore, nginx.conf,
   iam-policy.yaml, dispatch.yaml) — commit "Add deployment configs and architecture docs"
7. Add to .gitignore: repopack-output.txt, medconnect_app/*deployed*.js, analyze_output.txt,
   .env — then commit "Ignore generated artifacts"

Also: create a branch `restart/railway-postgres` from the result and switch to it.
All migration work happens on this branch. Show me the commit list when done.
```

**Verify:** `git log --oneline -8` looks right; you're on `restart/railway-postgres`.

---

## Prompt 0.6 — Feature audit: which docs/sample code are implemented vs TODO

> Before running this: copy the loose implementation docs and sample source files
> (currently in folders OUTSIDE the repo) into `docs/legacy-specs/` inside the repo,
> keeping their names. Rough sorting is fine — the agent does the reconciliation.

```
The folder docs/legacy-specs/ contains feature specification documents and sample
source files written during past planning sessions (Enhanced Medicine system,
Clinical Decision Support, health analysis, revenue/ads model, etc.). I no longer
remember which were actually implemented in this codebase and which remained ideas.

For EACH file in docs/legacy-specs/:
1. Identify what feature it describes (one line)
2. Search the actual codebase (controllers, services, DTOs, Flutter screens,
   MongoDB models) for evidence of implementation
3. Classify: IMPLEMENTED (cite the real files) / PARTIAL (what exists, what's
   missing) / NOT IMPLEMENTED (pure spec) / SUPERSEDED (describes an older
   approach the code moved past, e.g. Cloud Run docs)

Produce docs/FEATURE_AUDIT.md as a table: spec file → feature → status → evidence
→ recommended action (keep as backlog / archive / delete). Do not change any code.
Where a spec contains sample code that was never integrated (e.g., standalone
EnhancedMedicineService.cs or ClinicalDecisionSupportService.cs variants), say so
explicitly — these may become Phase 5 backlog items.
Also check the ~80 root-level *.md files against PROJECT_STATUS.md §9's
stale/superseded list and fold them into the same audit table.
```

**Verify:** skim FEATURE_AUDIT.md — this becomes your Phase 5 backlog source of truth.

---

## Prompt 1 — Phase 0: run locally with Dockerized SQL Server

```
Execute Phase 0 of docs/MIGRATION_PLAN.md (items 0.2–0.6). Goal: the app running
locally with ZERO code changes, using Docker for SQL Server since Cloud SQL is gone.

1. Create docker-compose.local.yml at repo root:
   - mcr.microsoft.com/mssql/server:2022-latest, port 1433, named volume,
     SA password from .env file (create .env.example with placeholders; .env is git-ignored)
2. Configure the local connection string WITHOUT editing appsettings.json:
   use `dotnet user-secrets` in MedConnect.API (init if needed) to override
   ConnectionStrings:SqlServer (note: that's the actual key name, NOT
   DefaultConnection) pointing at localhost,1433 (compose port maps 1433;
   the old 51433 was the Cloud SQL proxy convention — verify how Program.cs
   picks the connection string before assuming).
3. Same for AI keys: set Claude:ApiKey via user-secrets (I'll paste a fresh key
   into the terminal myself — prompt me when you need it, don't write it to any file).
   Gemini/Vertex OCR may fail locally until Phase 2 — that's acceptable; note it.
3b. Fix the retired Claude model IDs (MIGRATION_PLAN item 0.8): appsettings.json
   Claude:Model / DiagnosisModel / Models:* reference claude-3-haiku-20240307,
   claude-3-sonnet-20240229, claude-3-opus-20240229 — all shut down by Anthropic.
   Grep the entire repo (C# + Flutter) for "claude-3" literals. Update config
   defaults and any hardcoded strings to current model IDs (check
   docs.claude.com/en/docs/about-claude/models for exact current names; use the
   Haiku-class model as the cheap default like before). This is required for ANY
   Claude feature to work in the smoke test.
4. Run: docker compose up -d, then dotnet ef database update, then a seed script
   for the 5 test users from CLAUDE.md §5 (check if a seeder already exists in the
   codebase first — search for existing seed logic before writing new).
5. Start the API. Verify /health and /swagger respond.
6. Tell me the exact commands to start the Flutter web app, and which login to
   try first. Update MIGRATION_PLAN.md statuses and RUNBOOK.md as you go.
```

**Verify (you, manually):** log in as each of the 5 roles; click through dashboards; note anything broken in `docs/RUNBOOK.md`. Take your time here — this is the "remember how it works" step.

---

## Prompt 2 — Phase 1: PostgreSQL migration

```
Execute Phase 1 of docs/MIGRATION_PLAN.md. Follow CLAUDE.md §3 preservation rules.

1. Add Npgsql.EntityFrameworkCore.PostgreSQL. KEEP the SqlServer provider package.
2. Introduce Database:Provider config ("Postgres" default, "SqlServer" fallback)
   switching UseNpgsql/UseSqlServer in Program.cs and in a design-time
   DbContextFactory so `dotnet ef` works for both.
3. Move existing migrations to MedConnect.API/Migrations_SqlServer_Archive/ and
   exclude from compilation via csproj. Generate a fresh initial Npgsql migration.
   Watch for SQL Server-specific column types/annotations in the model snapshot
   (datetime2, nvarchar(max), IDENTITY) — the model should use provider-neutral
   configuration; fix mappings where needed.
4. Dapper audit: list every file in Repositories/ (and any raw SQL elsewhere —
   grep for "SELECT", "EXEC", "sp_"), check each query against the T-SQL→Postgres
   checklist in MIGRATION_PLAN.md item 1.4, fix what's needed, and write
   docs/DAPPER_AUDIT.md recording per-file: queries found, changes made, or "clean".
5. Add postgres:16-alpine to docker-compose.local.yml. Point user-secrets at it.
   dotnet ef database update + seed users.
6. Build must be clean. Then walk me through the same smoke test as Phase 0.
Update MIGRATION_PLAN.md and DECISIONS.md (record: why back to Postgres, what
Dapper changes were required).
```

**Verify:** all 5 role logins on Postgres; create a patient; if OCR is still blocked (Phase 2 pending), test a non-AI flow like patient CRUD + auth refresh.

---

## Prompt 3 — Phase 2: Vertex AI → Gemini API key

```
Execute Phase 2 of docs/MIGRATION_PLAN.md.

Context: identical models (gemini-2.5-flash / gemini-2.5-pro), identical prompts —
only transport changes. Vertex uses {region}-aiplatform.googleapis.com with service
-account auth; the Gemini API uses generativelanguage.googleapis.com with an API key.
Output quality must not change.

1. Find every Vertex AI call site (GeminiOcrService, GeminiDiagnosisService,
   OcrRefinementController path, ModelSelectionService, anything else — grep for
   aiplatform / PredictionService / VertexAI config section).
2. Add Gemini:Mode config = "ApiKey" (default) | "VertexAi". Keep the Vertex code
   path compiled and selectable; do not delete it.
3. Implement GeminiApiClient (plain HttpClient):
   POST https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent
   with x-goog-api-key header (NOT ?key= in the URL — cleaner for logs),
   contents/parts request body, inline_data base64 for images, generationConfig
   passthrough (temperature, maxOutputTokens, responseMimeType where used).
   Map responses to whatever shape the existing services expect so downstream
   parsing is untouched.
4. Replace legacy "gemini-1.5-pro" literals (MongoModels.cs, ConsultationService.cs,
   DiagnosisService.cs) with the configured model names.
5. Gemini:ApiKey via user-secrets (prompt me to paste it; free key from
   aistudio.google.com/apikey).
6. Smoke test: I'll upload a prescription image through the app; the OCR flow
   must produce a structured PrescriptionDocument like before.
Update MIGRATION_PLAN.md + DECISIONS.md.
```

**Verify:** scan a real prescription photo end-to-end; compare the parsed output quality to what you remember — it should be equivalent.

---

## Prompt 4 — Phase 3: storage abstraction

```
Execute Phase 3 of docs/MIGRATION_PLAN.md.

1. Define IFileStorage (UploadAsync, OpenReadAsync/proxy stream, DeleteAsync,
   ExistsAsync, and a GetPublicOrProxyUrl that returns an /api/Images proxy path —
   we no longer assume a public bucket).
2. Refactor the existing CloudStorageService GCS logic into GcsStorage : IFileStorage
   (behavior preserved, selectable later).
3. Implement LocalDiskStorage : IFileStorage rooted at Storage:LocalPath
   (default ./data/uploads locally; on Railway this will be the mounted volume).
   Safe path handling, subfolders per existing convention (prescriptions/ etc.).
4. Storage:Provider flag = "Local" (default) | "GCS" | "R2" (R2Storage: create the
   class with NotImplementedException + TODO comment — S3-compatible, later).
5. Route ImagesController and every upload site through IFileStorage.
6. Smoke test: upload → OCR → image renders in the app via the proxy endpoint.
Update MIGRATION_PLAN.md + DECISIONS.md.
```

**Verify:** prescription image round-trip works with files landing in `./data/uploads`.

---

## Prompt 5 — Phase 4a: restructure deploy artifacts (preservation)

```
Execute Phase 4 items 4.1 and 4.4 of docs/MIGRATION_PLAN.md.

1. Create deploy/gcp/ and MOVE (git mv, preserve history): MedConnect.API/app.yaml,
   dispatch.yaml, MedConnect.API/.gcloudignore, MedConnect.API/nginx.conf,
   MedConnect.API/iam-policy.yaml, Deploy-MedConnect.ps1, Deploy-Flutter-Production.ps1,
   Force-Deploy-Web.ps1, Start-SqlServerProxy.ps1, setup-gcp.ps1.
   Create deploy/android/ and move Android-Deploy.ps1.
2. Write deploy/gcp/README.md: what each file was for, what would need updating to
   return to GCP (App Engine expects app.yaml at project root — note the move),
   and the env-var mapping GCP used (Section__Key convention) which we keep everywhere.
3. Simplify CORS in Program.cs for Railway/standard hosting: re-enable a normal
   UseCors policy with origins from config (the existing CORS:AllowedOrigins array
   — note the section is uppercase "CORS" in appsettings.json; include
   localhost ports, *.vercel.app preview pattern if feasible, app.suhamai.com,
   suhamai.com). Move the old hand-rolled App Engine middleware code into
   deploy/gcp/notes.md verbatim before deleting it from Program.cs, with an
   explanation of WHY it existed (App Engine Flex stripped Origin headers).
4. Build + run + quick login check to confirm nothing broke.
Update MIGRATION_PLAN.md + DECISIONS.md.
```

**Verify:** app still runs locally; `deploy/gcp/` contains everything; CORS works from the Flutter dev origin.

---

## Prompt 6 — Phase 4b: Railway deployment

```
Execute Phase 4 items 4.2, 4.3, 4.5 of docs/MIGRATION_PLAN.md.

1. Dockerfile for MedConnect.API (check if one exists from the App Engine Flex era
   first — adapt it): multi-stage (sdk:8.0 build → aspnet:8.0 runtime), non-root
   user, listens on the PORT env var Railway injects
   (ASPNETCORE_URLS=http://0.0.0.0:${PORT}), HEALTHCHECK against /health.
2. deploy/railway/README.md with:
   - Service layout: postgres (Railway plugin) + api (this Dockerfile) + volume
     mounted at /data (set Storage__LocalPath=/data/uploads)
   - The COMPLETE env-var table: every Section__Key the app reads
     (ConnectionStrings__DefaultConnection built from Railway's DATABASE_URL parts,
     ConnectionStrings__MongoDB, Database__Provider=Postgres, Gemini__Mode=ApiKey,
     Gemini__ApiKey, Claude__ApiKey, Jwt__SecretKey/Issuer/Audience,
     Storage__Provider=Local, Storage__LocalPath, Cors__AllowedOrigins, Serilog level)
   - Step-by-step first deploy: railway init/link, add postgres, set vars, deploy,
     then run `dotnet ef database update` against the Railway DB (document both
     options: from local machine with the public connection string, or a one-off
     migration-on-startup flag), then seed users
   - Note: generate NEW values for Jwt__SecretKey and use NEW API keys here —
     the ones in git history are compromised (per PROJECT_STATUS.md §7).
3. If a railway.toml or nixpacks conflict could occur, add railway.toml pinning
   the Dockerfile build.
4. Walk me through the deploy interactively — I'll run the railway CLI / dashboard
   steps and paste outputs back to you.
Update MIGRATION_PLAN.md + RUNBOOK.md + DECISIONS.md when the API is live.
```

**Verify:** Railway URL `/health` OK, Swagger loads, login works against deployed API.

---

## Prompt 7 — Phase 4c: Flutter web on Vercel

```
Execute Phase 4 item 4.6 of docs/MIGRATION_PLAN.md.

1. In medconnect_app, make the API base URL clean per environment: use
   --dart-define=API_BASE_URL with String.fromEnvironment in
   lib/core/constants/api_constants.dart (keep current defaults as fallback;
   do NOT keep the old rewrite-the-source-file deploy trick from
   Deploy-Flutter-Production.ps1). Note: lib/config/api_config.dart is a dead
   duplicate — leave it, it's on the cleanup backlog.
2. Build: flutter build web --release --dart-define=API_BASE_URL=<railway url>/api
3. Vercel static deploy of build/web: create vercel.json with SPA rewrite
   (all routes → /index.html) and sane cache headers (immutable for hashed assets,
   no-cache for index.html and flutter_service_worker.js). This replaces the old
   App Engine no-store hack that caused the PWA staleness battle.
4. Document the whole flow in deploy/web/README.md including custom domain steps
   for app.suhamai.com later.
5. CORS check: the Vercel URL must be in Cors__AllowedOrigins on Railway.
Walk me through the vercel CLI steps interactively.
Update MIGRATION_PLAN.md + RUNBOOK.md.
```

**Verify:** open the Vercel URL, Quick Login all roles, scan one prescription end-to-end (image → OCR → medicine info). **That's the full restart complete.**

---

## Prompt 8 — Wrap-up & baseline tag

```
1. Update docs/MIGRATION_PLAN.md marking Phases 0–4 complete with dates.
2. Final DECISIONS.md entry summarizing the new stack: Railway (API+Postgres+volume),
   Gemini API key mode, local-disk storage, Vercel web — and the return paths
   (GCP via deploy/gcp/, SQL Server via Database:Provider, Vertex via Gemini:Mode,
   GCS via Storage:Provider).
3. Merge restart/railway-postgres to the main branch and tag it
   `v2.0-restart-baseline`.
4. Print a short "state of the project" summary I can paste into a new chat with
   any AI agent to bring it up to speed instantly.
```

---

## Later (Phase 5 — separate sessions, in this order)

1. **Security sprint** (before ANY public marketing): rotate every secret in git history, `[Authorize]` the minimal-API endpoints + AiModels/DiagnosisComparison/OcrRefinement/Images controllers, refresh-token store + rotation + tokenType check.
2. Mediscribe patient-chat port onto suhamai.com against this API (server-side AI, usage caps).
3. Kerala directory pages (programmatic SEO) + medicine pages from the Claude cache.
4. Doctor/lab/patient feature backlog from PROJECT_STATUS.md §8.
