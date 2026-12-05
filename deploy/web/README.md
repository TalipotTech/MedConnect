# deploy/web/ — Flutter web on Vercel (Phase 4.6)

> Written 2026-12-05 (DECISIONS #24). Live: **https://suhamai-web.vercel.app** → API
> `https://api-production-042a5e68.up.railway.app/api` (Railway, see `../railway/README.md`).
> The Android pilot APK uses the same `API_BASE_URL` mechanism — see `docs/RUNBOOK.md` §7.

## How it fits together

| Piece | Where | Notes |
|---|---|---|
| API base URL | `medconnect_app/lib/core/constants/api_constants.dart` | `--dart-define=API_BASE_URL=<https://host/api>` wins; legacy fallbacks (dead appspot for web release, `127.0.0.1:5000` otherwise) only when not passed. `apiOrigin` strips only the trailing `/api` (the Railway host itself starts with `api`) |
| Hosting config | `medconnect_app/vercel.json` | No build on Vercel (`framework: null`, empty install/build), serves `build/web`; SPA rewrite for extensionless paths → `/index.html`; cache headers (below) |
| Upload filter | `medconnect_app/.vercelignore` | Uploads only `vercel.json` + `build/web` (keeps source, `.env.local`, Android keystore etc. local) |
| Project link | `medconnect_app/.vercel/` (git-ignored) | Vercel project **`suhamai-web`**, scope `sameesh-kumars-projects`, CLI account `talipottech` |
| CORS | Railway api variable `CORS__AllowedOrigins__7=https://suhamai-web.vercel.app` | Indexes 0–6 are the committed localhost dev origins; add custom domains as `__8`, `__9`… |

**Not git-connected on purpose.** `vercel link` tried to connect the GitHub repo and failed (org
permissions) — that is fine: Vercel cannot run `flutter build`, so push-triggered builds would only
publish an empty site. Deploys are CLI uploads of a locally built `build/web`.

## Caching — why nothing is `immutable`

Flutter 3.38 web output is **not content-hashed** (`main.dart.js`, `flutter_bootstrap.js`,
`assets/*`, `canvaskit/*` keep fixed names across releases). Marking any of them `immutable` would
recreate the old PWA staleness battle. So:

| Path | Cache-Control | Why |
|---|---|---|
| everything (default) | `public, max-age=0, must-revalidate` | browser revalidates via ETag → 304 when unchanged, new bytes right after a deploy |
| `/`, `index.html`, `flutter_bootstrap.js`, `flutter_service_worker.js`, `sw.js`, `version.json`, `manifest.json` | `no-cache` | entry points must never be served stale |
| `/icons/*` | `public, max-age=86400` | rarely change; a day of staleness is harmless |

This replaces the App Engine-era no-store handling (`deploy/gcp/`). Left as-is (not in scope,
harmless): the custom `web/sw.js` (network-first for JS, never caches `/api/`) and the legacy
cache-busting `<meta>` tags in `web/index.html`. If a hashed-asset pipeline is ever added, only
then introduce `immutable` for those paths.

## Deploy (routine)

```powershell
./deploy/web/Deploy-Web.ps1                 # build against Railway + deploy to production
./deploy/web/Deploy-Web.ps1 -Preview        # preview URL instead (NOT in CORS → API calls fail there)
./deploy/web/Deploy-Web.ps1 -ApiBaseUrl https://api.suhamai.com/api   # after the API custom domain exists
```

⚠️ **Deploy from outside the git repo** (the script does this: it stages `vercel.json`,
`.vercelignore`, `.vercel/project.json` and `build/web` into `%TEMP%\suhamai-web-deploy` and runs
`vercel deploy --cwd` there). Run inside the repo, the CLI attaches the HEAD commit and Vercel
rejects the deployment with `DEPLOYMENT_BLOCKED` / `TEAM_ACCESS_REQUIRED` because the commit author
(git user `Ensate`) is not a member of the Vercel team — a Hobby team cannot add members. The very
first deploy (2026-12-05) slipped through; the second was blocked.

Manual equivalent: `flutter build web --release --dart-define=API_BASE_URL=https://api-production-042a5e68.up.railway.app/api`
in `medconnect_app/`, copy the four items above into an empty folder outside the repo, then
`vercel deploy --prod --yes --cwd <that folder>`.

Testing in Claude's in-app browser pane: Flutter paints nothing while the pane is hidden
(`document.visibilityState === 'hidden'`) — a blank screenshot there is not a broken deploy.

Verify: `vercel ls suhamai-web`; open the URL, Quick Login (Doctor/Pharmacy/Admin/Lab buttons;
Patient `9876543211` / `Patient@123` via the form) → each lands on its dashboard; console clean.
Rollback: `vercel rollback` (or dashboard → Deployments → Promote an older one).

## First-time setup (already done 2026-12-05 — for a new machine/account)

1. `npm i -g vercel` → `vercel login` (device-code flow; approve in the browser — a browser-only
   sign-in on vercel.com does NOT log the CLI in).
2. In `medconnect_app/`: `vercel link --yes --project suhamai-web` (creates `.vercel/` and a
   git-ignored `.env.local` with a short-lived `VERCEL_OIDC_TOKEN` — not used by the app).
3. Build + `vercel deploy --prod --yes`.
4. Railway: `railway variables --service api --set "CORS__AllowedOrigins__7=https://suhamai-web.vercel.app"`
   (redeploys the api). Check: an `OPTIONS /api/auth/login` with that `Origin` returns
   `Access-Control-Allow-Origin: https://suhamai-web.vercel.app`; an unknown origin gets none.

## Custom domain later (app.suhamai.com)

1. Vercel: `vercel domains add app.suhamai.com suhamai-web` (or dashboard → Project → Settings →
   Domains). Vercel shows the DNS record: a **CNAME `app` → `cname.vercel-dns.com`** at the
   suhamai.com DNS provider. HTTPS is issued automatically once DNS resolves.
2. Railway CORS: add `CORS__AllowedOrigins__8=https://app.suhamai.com` (keep `__7` until the
   vercel.app URL is retired).
3. If the API also moves to `api.suhamai.com` (Railway → api → Settings → Networking → Custom
   Domain, CNAME to the target Railway shows), rebuild with
   `-ApiBaseUrl https://api.suhamai.com/api` — web **and** the Android APK (it is baked in at build time).
4. Stored media URLs are relative (`/api/images/file/...`, DECISIONS #19), so an API domain change
   needs no data migration.
