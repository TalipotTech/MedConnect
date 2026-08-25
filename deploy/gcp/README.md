# deploy/gcp/ — archived Google App Engine deployment (the road back)

> Moved here in Phase 4.1 (2026-08-25) from the repo root / `MedConnect.API/`. Nothing was
> deleted (CLAUDE.md §3): this folder is everything needed to run MedConnect on GCP again.
> The binaries are unchanged — **returning to GCP is configuration, not code**.

## What each file was

| File | Original location | Purpose |
|---|---|---|
| `app.yaml` | `MedConnect.API/app.yaml` | App Engine **Flex** spec for the `suhamai-api` service (custom runtime/Docker, 1–3 instances, Cloud SQL beta_settings, `/health` checks, catch-all handler so OPTIONS reaches the app). **Sanitized** — see below |
| `dispatch.yaml` | repo root | Domain routing for the shared GCP project (`api.suhamai.com` → suhamai-api, `app.suhamai.com` → suhamai-web, unrelated Ensate apps on default/tutorials). Deploy with `gcloud app deploy dispatch.yaml` |
| `.gcloudignore` | `MedConnect.API/` | Upload excludes for `gcloud app deploy` |
| `nginx.conf` | `MedConnect.API/` | Custom nginx config used by the Flex custom-runtime image |
| `iam-policy.yaml` | `MedConnect.API/` | IAM bindings snapshot for the service accounts (Cloud SQL client, storage) |
| `Deploy-MedConnect.ps1` | repo root | Build + `gcloud app deploy` of the API from a workstation |
| `Deploy-Flutter-Production.ps1` | repo root | Flutter web release build → `medconnect_app/static/` → deploy `suhamai-web` (App Engine **Standard** python311 static hosting) |
| `Force-Deploy-Web.ps1` | repo root | Same as above but skips build caching checks |
| `Start-SqlServerProxy.ps1` | repo root | Ran `cloud-sql-proxy.exe` locally on port 51433 (the origin of the `127.0.0.1,51433` connection-string convention) |
| `setup-gcp.ps1` | repo root | One-time project bootstrap (APIs, service accounts) |
| `notes.md` | — (new) | Verbatim archive of GCP-specific code removed from `Program.cs` in Phase 4.4 (App Engine CORS middleware, Cloud SQL socket rewrite) with explanations |
| `Dockerfile.appengine` | `MedConnect.API/Dockerfile` | App Engine Flex custom-runtime image — **bundles cloud_sql_proxy** (downloaded at build, started by start.sh on :1433). Replaced in Phase 4.2 by a proxy-free Railway Dockerfile |
| `start.appengine.sh` | `MedConnect.API/start.sh` | Entrypoint that launched cloud_sql_proxy before the app when `DB_INSTANCE_CONNECTION_NAME` was set |

`../android/Android-Deploy.ps1` (moved alongside) builds the Android APK/AAB — not GCP-specific.

## ⚠️ app.yaml was sanitized

The tracked file used to contain real values for `Database__Password`, `ConnectionStrings__MongoDB`
and `Jwt__SecretKey`. They remain in git history and were already on the burned-credentials list
(docs/DECISIONS.md — never reuse them). Before any redeploy, inject fresh values for:
`Database__Password`, `ConnectionStrings__MongoDB`, `Jwt__SecretKey`, `Claude__ApiKey`,
and `Gemini__ApiKey` (when staying in ApiKey mode).

## How to go back to GCP

1. **Location expectation**: `gcloud app deploy` wants `app.yaml` next to the app — copy it back
   to `MedConnect.API/app.yaml` (with real env values filled in) or pass `--appyaml=deploy/gcp/app.yaml`.
   `dispatch.yaml` deploys from anywhere.
2. **Flip the provider flags** (all config, no code):
   - `Database__Provider=SqlServer` **and** `Database__UseCloudSqlSocket=true` → re-enables the
     production Cloud-SQL-Proxy connection-string rewrite (Phase 4.4 gate; without the second
     flag it never fires). Or keep Postgres and point `ConnectionStrings__Postgres` at Cloud SQL
     for PostgreSQL — the app no longer cares.
   - `Gemini__Mode=VertexAi` → back to the regional aiplatform endpoint with ADC (the Vertex
     path is still compiled). `VertexAI__FlashModel`/`ProModel` name the models either way.
   - `Storage__Provider=GCS` → `GcsStorage` (behavior identical to the pre-Phase-3
     CloudStorageService: ACL-fallback uploads, signed URLs). `GCP__BucketName` selects the bucket.
3. **CORS**: add the App Engine / suhamai.com origins to `CORS__AllowedOrigins__N` env vars.
   If App Engine Flex still strips Origin headers, the old workaround middleware is preserved
   verbatim in `notes.md` — reinstate only if the standard `UseCors` provably fails there.
4. Deploy: `.\Deploy-MedConnect.ps1` (API), `.\Deploy-Flutter-Production.ps1` (web),
   `gcloud app deploy dispatch.yaml` (domains).

Same binaries, same migrations, same seeder — verified portable by CLAUDE.md §3 rules
(no hardcoded URLs/keys/buckets in code; every environment difference is a `Section__Key` env var).
