# HANDOFF.md — session report for the next agent

> Written 2026-08-25 at the end of the restart sessions (Aug 17–25). Read this FIRST, then
> `CLAUDE.md` (rules) → `docs/MIGRATION_PLAN.md` (checklist) → `docs/DECISIONS.md` (#10–#17, why).
> Branch: `restart/railway-postgres` (all work; `main` is the pre-restart baseline `49fd656`). Tree clean.

## 1. Where the project stands

| Phase | Status |
|---|---|
| 0 — run locally again | ✅ closed. App runs, all 5 roles log in, Flutter web verified |
| 1 — PostgreSQL migration | ✅ closed. **Postgres is the committed default provider**; SQL Server preserved behind `Database:Provider` |
| 2 — Vertex → Gemini API key | ✅ **code done**, `Gemini:Mode=ApiKey` default, Gemini 3 series models. Only 2.5 (live OCR smoke test) open — blocked on billing, see §3 |
| 3 — storage abstraction (`IFileStorage`) | ⬜ **next up** — nothing started |
| 4 — Railway deploy | ⬜ untouched |
| 5 — features | ⛔ do not start (CLAUDE.md §2); backlog lives in `docs/FEATURE_AUDIT.md` B1–B14 |

## 2. Local environment (this machine, works today)

- **Containers** (Docker Desktop; WSL disk on G:): `medconnect-postgres` (postgis/postgis:16-3.4, host **55432** — a native Windows Postgres owns 5432; never bind 5432), `medconnect-mongo` (mongo:7, 27017 — a **stopped** Windows "MongoDB" 8.0 service also exists; leave it stopped, it fights for 27017), `medconnect-sqlserver` (2022, 51433, only needed for the SqlServer fallback path).
- **Run**: `docker compose -f docker-compose.local.yml up -d postgres` (+` mongo` if recreated) → `cd MedConnect.API && dotnet run` → :5000. EF seeder creates all 5 CLAUDE.md §5 test users idempotently. Flutter web: `.claude/launch.json` has a `flutter-web` config (port 3000, CORS already allows it).
- **user-secrets** (Development only) currently hold: `ConnectionStrings:Postgres` (55432, password from `.env`), `ConnectionStrings:SqlServer`, `ConnectionStrings:MongoDB` = `mongodb://localhost:27017/medconnect`, `Database:Provider=Postgres` (redundant with committed default, harmless), `Claude:ApiKey` (valid, org unfunded), `Gemini:ApiKey` (valid, project unfunded), `Jwt:SecretKey`.
- Login API quirk: the JSON field is **`phone`**, not `phoneNumber` (`LoginRequest` in `DTOs/ApiDTOs.cs`).

## 3. The two money gates (only real blockers)

Both AI providers are wired correctly and fail ONLY on billing. The user said they'll "update the pricing later" — do not nag, but re-run the gates when told:

1. **Claude** — key authenticates against `/v1/models`; live calls → 400 `credit balance too low`. When funded: 10-token Haiku call (`claude-haiku-4-5`), then `GET /api/medicine/info/paracetamol` (was a clean 500 before). Gate commands in RUNBOOK §1e.
2. **Gemini** — key (53 chars) authenticates; `gemini-3.7-flash` resolves; 429 `RESOURCE_EXHAUSTED: prepayment credits depleted` (AI Studio project is on exhausted prepay — top up at ai.studio/projects, or a key from a free-tier project works too).
   **2.5 OCR smoke test, ready to run the moment billing works** — test corpus is the git-tracked **`testfiles/`** dir (28 numbered scans + `prescription.jpg`, `prescsam2.jpeg`, `Presc-kims.jpeg`, consultations, lab reports). Expected content for the user's sample (5 meds, human-read baseline): Exib MR 1-0-1 ×7d; Tendoaid 1-0-1 ×7d (circled); Rabitab-DSR 1 OD ×7d; Deflowac 6 mg 1-0-1 ×7d; Rosuvastatin 10 mg HS ×1 month. Quick direct check without the app:
   `curl -s https://generativelanguage.googleapis.com/v1beta/models/gemini-3.7-flash:generateContent -H "x-goog-api-key: $KEY" ...` then the app path via `POST /api/v1/prescription-scans/scan` — ⚠️ the app path also needs storage upload, which is GCS/ADC today → may fail before OCR until **Phase 3** lands. That is expected and is the argument for doing Phase 3 next; `OcrController` endpoints may test OCR without storage — check first.

## 4. What Phase 1+2 changed (architecture deltas since PROJECT_STATUS.md)

- `Program.cs` branches EF on `Database:Provider`; `Data/DesignTimeDbContextFactory.cs` gives `dotnet ef` the same switch. Committed default = Postgres.
- One fresh `Migrations/…_InitialPostgres` migration (20 tables, postgis, geography). Old SqlServer migrations + T-SQL seeder archived in `Migrations_SqlServer_Archive/` (csproj `<Compile Remove>`; CLAUDE.md forbids deleting).
- All 4 Dapper repos go through `Data/DbConnectionFactory.cs` (`IDbConnectionFactory` + `SqlDialect`). Raw SQL is dual-provider: double-quoted PascalCase identifiers, parameterized times/bools, dialect-branched geography + `RETURNING`. Full audit: `docs/DAPPER_AUDIT.md` (read the residual-risks section: no GIST index on `providers."Location"` yet; timestamptz needs Kind=Utc `DateTime`s).
- `Services/GeminiApiClient.cs` (`IGeminiApiClient`) is the ONLY Gemini transport; `Gemini:Mode` = `ApiKey` (default) | `VertexAi` (compiled, for the road back to GCP). Model names flow from `VertexAI:FlashModel`/`ProModel` (section name historical, both modes read it): **`gemini-3.7-flash`** / **`gemini-3.1-pro-preview`** (user chose 3-series; no stable 3-series Pro exists yet — swap in config when one ships). No hardcoded `gemini-*` literals remain in controllers/services.
- New EF `Services/DatabaseSeeder.cs` (provider-neutral, all 5 roles, BCrypt).

## 5. Verified-working matrix (Postgres, 2026-08-21)

5 role logins; doctor profile w/ details; consultations & prescriptions CRUD; `/api/AiModels/available` (3 Claude tiers + 2 Gemini 3-series, 0.03–0.16 s — Mongo cache-index constructor hang is fixed); Dapper provider get-by-id/get-by-user/nearby with a real PostGIS round-trip (register with lat/lng → approve → found at ~1.2 km); `INSERT … RETURNING "Id"`. Claude endpoints fail with a clean JSON 500 (billing), nothing crashes.

## 6. Known traps for the next session (cost real debugging time)

- `dotnet ef database update --no-build` **right after** `migrations add` silently applies nothing — build first (the migration isn't compiled yet; it even creates an empty `__EFMigrationsHistory`).
- sqlcmd DML on `patients` (SqlServer side) needs `-I` — spatial index requires QUOTED_IDENTIFIER ON (Msg 1934).
- Port squatters on this machine: native Postgres on 5432, Windows MongoDB service (stopped) for 27017, old cloud-sql convention on 51433. Compose already encodes the safe ports.
- Docker Desktop sometimes wedges after reboot ("unable to start", `docker-desktop` WSL distro Stopped) → `wsl --shutdown`, kill Docker processes, relaunch. C: hovers near-full; images/WSL live on G:.
- Flutter web in the in-app browser pane: the tab must be visible to composite frames; enable semantics via `flt-semantics-placeholder` before `read_page`.
- Add-patient looks broken but isn't: `GET /api/patients/search` only returns patients with a consultation with the logged-in doctor (backlog **B14**, PROJECT_STATUS §4c).

## 7. Decisions still owned by the user (pending)

- **DECISIONS #12**: `medconnect_app/lib/` was git-ignored historically; source now committed on the branch, but the ignore-rule cleanup decision is open.
- Claude + Gemini billing top-ups (§3). Atlas M0 cluster — only needed at Phase 4 (local Mongo container fine until then).
- Housekeeping deletions (doc duplicates, dead screens) — must stay their own reviewed task (CLAUDE.md §3/§7).

## 8. Suggested opening move for the next session

Start **Phase 3** (`IFileStorage`: Local | GCS | R2 behind `Storage:Provider`, default Local) — it needs no external credits, unblocks the full scan pipeline for the 2.5 test, and is the last code phase before Railway. Checklist 3.1–3.4 in MIGRATION_PLAN; the GCS code to refactor is `Services/CloudStorageService.cs` (note its `null!` StorageClient trick in `Program.cs` — that pattern disappears once `Storage:Provider=Local` is default).
