<#
.SYNOPSIS
  Smoke test for a deployed (or locally containerised) MedConnect API.
  Phase 4.5 / 4.7 gate: /health, /swagger, 5 role logins, upload, image proxy.

.EXAMPLE
  ./deploy/railway/Smoke-Test.ps1 -BaseUrl https://<app>.up.railway.app
  ./deploy/railway/Smoke-Test.ps1 -BaseUrl http://localhost:7080

.NOTES
  Upload uses POST /api/ocr/prescription (stores the file BEFORE calling Gemini). While Gemini
  billing is unfunded that endpoint returns 500 without imageUrl; the file is still stored.
  Then grab the object path from the api logs line "Stored N bytes at prescriptions/<guid>.jpg"
  and re-run with -ObjectPath prescriptions/<guid>.jpg to check the proxy leg.
  Credentials are the seeded TEST users (CLAUDE.md §5) — only valid while SEED_TEST_USERS=true seeded them.
#>
param(
    [Parameter(Mandatory)] [string] $BaseUrl,
    [string] $ImageFile = (Join-Path $PSScriptRoot '..\..\testfiles\prescription.jpg'),
    [string] $ObjectPath
)

$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')
$results = [System.Collections.Generic.List[object]]::new()
function Add-Result($name, $ok, $detail) {
    $results.Add([pscustomobject]@{ Check = $name; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
}
function Invoke-Probe($uri, $method = 'GET', $headers = @{}, $body = $null, $contentType = $null) {
    $p = @{ Uri = $uri; Method = $method; Headers = $headers; SkipHttpErrorCheck = $true; TimeoutSec = 120 }
    if ($body) { $p.Body = $body }
    if ($contentType) { $p.ContentType = $contentType }
    Invoke-WebRequest @p
}

# 1. Health
$r = Invoke-Probe "$BaseUrl/health"
Add-Result '/health' ($r.StatusCode -eq 200 -and $r.Content -eq 'Healthy') "$($r.StatusCode) $($r.Content)"

# 2. Swagger
$r = Invoke-Probe "$BaseUrl/swagger/v1/swagger.json"
$paths = if ($r.StatusCode -eq 200) { (($r.Content | ConvertFrom-Json).paths.PSObject.Properties | Measure-Object).Count } else { 0 }
Add-Result '/swagger (json)' ($r.StatusCode -eq 200) "$($r.StatusCode), $paths paths"
$r = Invoke-Probe "$BaseUrl/swagger/index.html"
Add-Result '/swagger (UI)' ($r.StatusCode -eq 200) "$($r.StatusCode)"

# 3. Logins (seeded test users, CLAUDE.md §5)
$users = [ordered]@{
    Admin    = @('+919900000001', 'AdminTest@123')
    Doctor   = @('9876543210',    'Doctor@123')
    Pharmacy = @('9876543212',    'Pharmacy@123')
    Lab      = @('+918800000001', 'LabTest@123')
    Patient  = @('9876543211',    'Patient@123')
}
$tokens = @{}
foreach ($role in $users.Keys) {
    $body = @{ phone = $users[$role][0]; password = $users[$role][1] } | ConvertTo-Json
    $r = Invoke-Probe "$BaseUrl/api/auth/login" 'POST' @{} $body 'application/json'
    $tok = if ($r.StatusCode -eq 200) { ($r.Content | ConvertFrom-Json).accessToken } else { $null }
    if ($tok) { $tokens[$role] = $tok }
    Add-Result "login $role" ([bool]$tok) "$($r.StatusCode)"
}

# 4. Upload (Doctor) + 5. image proxy
if (-not $ObjectPath -and $tokens.Doctor -and (Test-Path $ImageFile)) {
    $form = @{ image = Get-Item $ImageFile }
    $r = Invoke-WebRequest -Uri "$BaseUrl/api/ocr/prescription" -Method Post -Form $form `
        -Headers @{ Authorization = "Bearer $($tokens.Doctor)" } -SkipHttpErrorCheck -TimeoutSec 180
    $json = try { $r.Content | ConvertFrom-Json } catch { $null }
    if ($json.imageUrl) {
        $ObjectPath = $json.imageUrl
        Add-Result 'upload (ocr/prescription)' $true "$($r.StatusCode), imageUrl=$($json.imageUrl)"
    } else {
        $detail = if ($json.details) { $json.details } else { $r.Content }
        if ($detail.Length -gt 160) { $detail = $detail.Substring(0, 160) + '...' }
        Add-Result 'upload (ocr/prescription)' $false "$($r.StatusCode) no imageUrl (OCR leg: $detail) — file is likely stored; find 'Stored ... at' in api logs and re-run with -ObjectPath"
    }
}
if ($ObjectPath) {
    $proxy = if ($ObjectPath -match '^https?://') { $ObjectPath }
             elseif ($ObjectPath.StartsWith('/')) { "$BaseUrl$ObjectPath" }
             else { "$BaseUrl/api/images/file/$ObjectPath" }
    $tmp = New-TemporaryFile
    $r = Invoke-WebRequest -Uri $proxy -OutFile $tmp -PassThru -SkipHttpErrorCheck -TimeoutSec 60
    $same = $false
    if ($r.StatusCode -eq 200 -and (Test-Path $ImageFile)) {
        $same = (Get-FileHash $tmp).Hash -eq (Get-FileHash $ImageFile).Hash
    }
    Add-Result 'image proxy' ($r.StatusCode -eq 200) "$($r.StatusCode) $($r.Headers['Content-Type']) sha256-match=$same"
    Remove-Item $tmp -ErrorAction SilentlyContinue
}

$results | Format-Table -AutoSize
$failed = @($results | Where-Object Result -eq 'FAIL').Count
"$($results.Count - $failed)/$($results.Count) passed"
