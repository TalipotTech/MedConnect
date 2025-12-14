param(
    [string]$FilePath = "consultation_fhir.json"
)

function Test-FHIREncounter {
    param($Fhir)
    
    $errors = @()
    $warnings = @()
    
    # Required fields validation
    if (-not $Fhir.resourceType) { $errors += "Missing resourceType" }
    elseif ($Fhir.resourceType -ne "Encounter") { $errors += "Invalid resourceType: $($Fhir.resourceType)" }
    
    if (-not $Fhir.status) { $errors += "Missing status" }
    elseif ($Fhir.status -notin @("planned", "arrived", "triaged", "in-progress", "onleave", "finished", "cancelled", "entered-in-error", "unknown")) {
        $errors += "Invalid status: $($Fhir.status)"
    }
    
    if (-not $Fhir.class) { $errors += "Missing class" }
    else {
        if (-not $Fhir.class.system) { $warnings += "class.system is recommended" }
        if (-not $Fhir.class.code) { $errors += "Missing class.code" }
    }
    
    # Check subject (patient reference)
    if (-not $Fhir.subject) { $warnings += "No subject (patient) reference" }
    
    # Check period
    if ($Fhir.period -and $Fhir.period.start) {
        # Validate date format (YYYY-MM-DD or full datetime)
        if ($Fhir.period.start -notmatch '^\d{4}-\d{2}-\d{2}') {
            $warnings += "period.start should be in YYYY-MM-DD format"
        }
    }
    
    # Return results
    @{
        Valid = ($errors.Count -eq 0)
        Errors = $errors
        Warnings = $warnings
    }
}

function Test-FHIRDiagnosticReport {
    param($Fhir)
    
    $errors = @()
    $warnings = @()
    
    if ($Fhir.resourceType -ne "DiagnosticReport") { 
        $errors += "Invalid resourceType: $($Fhir.resourceType)" 
    }
    
    if (-not $Fhir.status) { $errors += "Missing status" }
    if (-not $Fhir.code) { $errors += "Missing code" }
    
    @{
        Valid = ($errors.Count -eq 0)
        Errors = $errors
        Warnings = $warnings
    }
}

function Test-FHIRBundle {
    param($Fhir)
    
    $errors = @()
    $warnings = @()
    
    if ($Fhir.resourceType -ne "Bundle") { 
        $errors += "Invalid resourceType: $($Fhir.resourceType)" 
    }
    
    if (-not $Fhir.type) { $errors += "Missing Bundle type" }
    
    @{
        Valid = ($errors.Count -eq 0)
        Errors = $errors
        Warnings = $warnings
    }
}

# Main validation
try {
    $fhir = Get-Content $FilePath | ConvertFrom-Json
    
    Write-Host "`n═══════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host " FHIR R4 Validation Report" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan
    
    Write-Host "File: $FilePath" -ForegroundColor White
    Write-Host "Resource Type: $($fhir.resourceType)`n" -ForegroundColor White
    
    # Route to appropriate validator
    $result = switch ($fhir.resourceType) {
        "Encounter" { Test-FHIREncounter -Fhir $fhir }
        "DiagnosticReport" { Test-FHIRDiagnosticReport -Fhir $fhir }
        "Bundle" { Test-FHIRBundle -Fhir $fhir }
        default { 
            @{
                Valid = $false
                Errors = @("Unsupported resource type: $($fhir.resourceType)")
                Warnings = @()
            }
        }
    }
    
    # Display results
    if ($result.Valid) {
        Write-Host "✅ VALIDATION PASSED" -ForegroundColor Green
        Write-Host "   The FHIR resource is structurally valid.`n" -ForegroundColor Green
    } else {
        Write-Host "❌ VALIDATION FAILED" -ForegroundColor Red
        Write-Host "   Found $($result.Errors.Count) error(s).`n" -ForegroundColor Red
    }
    
    if ($result.Errors.Count -gt 0) {
        Write-Host "Errors:" -ForegroundColor Red
        $result.Errors | ForEach-Object { Write-Host "  • $_" -ForegroundColor Red }
        Write-Host ""
    }
    
    if ($result.Warnings.Count -gt 0) {
        Write-Host "Warnings:" -ForegroundColor Yellow
        $result.Warnings | ForEach-Object { Write-Host "  • $_" -ForegroundColor Yellow }
        Write-Host ""
    }
    
    # Display key fields
    Write-Host "Key FHIR Fields:" -ForegroundColor Cyan
    Write-Host "  Resource Type: $($fhir.resourceType)"
    if ($fhir.id) { Write-Host "  ID: $($fhir.id)" }
    if ($fhir.status) { Write-Host "  Status: $($fhir.status)" }
    if ($fhir.subject) { Write-Host "  Subject: $($fhir.subject.display -or $fhir.subject.reference)" }
    if ($fhir.period) { Write-Host "  Period: $($fhir.period.start) to $($fhir.period.end)" }
    
    Write-Host "`n═══════════════════════════════════════════════`n" -ForegroundColor Cyan
    
} catch {
    Write-Host "❌ ERROR: Failed to parse FHIR JSON" -ForegroundColor Red
    Write-Host "   $($_.Exception.Message)" -ForegroundColor Red
}
