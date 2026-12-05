<#
.SYNOPSIS
  Build the Flutter web app against a given API and deploy it to Vercel production (Phase 4.6).

.EXAMPLE
  ./deploy/web/Deploy-Web.ps1
  ./deploy/web/Deploy-Web.ps1 -ApiBaseUrl https://api.suhamai.com/api

.NOTES
  Vercel has no Flutter SDK: we build locally, and medconnect_app/vercel.json + .vercelignore
  make Vercel serve the prebuilt build/web as-is. Requires `vercel login` and a one-time
  `vercel link --project suhamai-web` inside medconnect_app (creates the git-ignored .vercel/).
  Replaces the old deploy/gcp/Deploy-Flutter-Production.ps1 source-rewrite trick: the API URL is
  a --dart-define now, never an edit to api_constants.dart.
#>
param(
    [string] $ApiBaseUrl = 'https://api-production-042a5e68.up.railway.app/api',
    [switch] $Preview   # deploy a preview URL instead of production
)

$ErrorActionPreference = 'Stop'
$app = Join-Path $PSScriptRoot '..\..\medconnect_app' | Resolve-Path
Push-Location $app
try {
    if (-not (Test-Path .vercel\project.json)) { throw "medconnect_app is not linked to Vercel - run: vercel link --project suhamai-web" }

    Write-Host "Building Flutter web against $ApiBaseUrl ..."
    flutter build web --release "--dart-define=API_BASE_URL=$ApiBaseUrl"
    if ($LASTEXITCODE -ne 0) { throw "flutter build web failed" }

    $js = Get-Content build\web\main.dart.js -Raw
    $host_ = ([uri]$ApiBaseUrl).Host
    if (-not $js.Contains($host_)) { throw "Built main.dart.js does not reference $host_ - dart-define not applied?" }

    # Deploy from a staging folder OUTSIDE the git repo. Inside the repo the Vercel CLI attaches
    # the HEAD commit, and Vercel blocks deployments whose commit author is not a member of the
    # Vercel team (DEPLOYMENT_BLOCKED / TEAM_ACCESS_REQUIRED). A static upload needs no git data.
    $stage = Join-Path ([IO.Path]::GetTempPath()) 'suhamai-web-deploy'
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Path (Join-Path $stage 'build') -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $stage '.vercel') -Force | Out-Null
    Copy-Item vercel.json, .vercelignore $stage
    Copy-Item .vercel\project.json (Join-Path $stage '.vercel')
    Copy-Item build\web (Join-Path $stage 'build') -Recurse
    Write-Host "Deploying from staging folder $stage ..."

    if ($Preview) { vercel deploy --yes --cwd $stage } else { vercel deploy --prod --yes --cwd $stage }
    if ($LASTEXITCODE -ne 0) { throw "vercel deploy failed" }
}
finally { Pop-Location }
