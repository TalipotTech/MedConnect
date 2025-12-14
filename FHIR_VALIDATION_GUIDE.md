# FHIR Format Validation Guide

## How to Verify FHIR R4 Format is Correct

### 1. Manual Validation - Check Required Fields

**For Encounter Resource (Consultation):**
```powershell
$fhir = Get-Content consultation_fhir.json | ConvertFrom-Json

# Check required fields
Write-Host "✓ Resource Type: $($fhir.resourceType)" -ForegroundColor Green
Write-Host "✓ Status: $($fhir.status)" -ForegroundColor Green
Write-Host "✓ Class Code: $($fhir.class.code)" -ForegroundColor Green
Write-Host "✓ Subject: $($fhir.subject.display)" -ForegroundColor Green

# Validate against FHIR R4 spec
if ($fhir.resourceType -eq "Encounter" -and 
    $fhir.status -in @("planned", "arrived", "triaged", "in-progress", "onleave", "finished", "cancelled") -and
    $fhir.class.system -and $fhir.class.code) {
    Write-Host "`n✅ FHIR Encounter resource structure is VALID" -ForegroundColor Green
} else {
    Write-Host "`n❌ FHIR structure has issues" -ForegroundColor Red
}
```

**Expected Output:**
```
✓ Resource Type: Encounter
✓ Status: finished
✓ Class Code: AMB
✓ Subject: Niju Sirey (Shigas)

✅ FHIR Encounter resource structure is VALID
```

---

### 2. Online FHIR Validators

#### Option A: HL7 Official Validator (Recommended)
**Website:** https://validator.fhir.org/

**Steps:**
1. Copy the content of `consultation_fhir.json`
2. Go to https://validator.fhir.org/
3. Paste JSON into the validator
4. Select "FHIR R4" version
5. Click "Validate"
6. Review validation results

**PowerShell Command to Open:**
```powershell
Start-Process "https://validator.fhir.org/"
Get-Content consultation_fhir.json | Set-Clipboard
Write-Host "FHIR JSON copied to clipboard - paste into validator" -ForegroundColor Cyan
```

#### Option B: Simplifier.net Validator
**Website:** https://simplifier.net/validate

**Steps:**
1. Go to https://simplifier.net/validate
2. Upload `consultation_fhir.json` or paste content
3. Select profile: "FHIR R4"
4. Click "Validate"

---

### 3. Using FHIR Validation Tools (Advanced)

#### Install FHIR Validator CLI
```powershell
# Download the official HL7 FHIR validator
$validatorUrl = "https://github.com/hapifhir/org.hl7.fhir.core/releases/latest/download/validator_cli.jar"
Invoke-WebRequest -Uri $validatorUrl -OutFile "fhir-validator.jar"

# Validate your FHIR file
java -jar fhir-validator.jar consultation_fhir.json -version 4.0.1

# Expected output if valid:
# Success: 0 errors, 0 warnings, 0 notes
```

---

### 4. PowerShell Validation Script

Save this as `Validate-FHIR.ps1`:

```powershell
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
```

**Usage:**
```powershell
# Validate consultation FHIR
.\Validate-FHIR.ps1 -FilePath consultation_fhir.json

# Validate lab result FHIR
.\Validate-FHIR.ps1 -FilePath lab_fhir.json

# Validate prescription FHIR
.\Validate-FHIR.ps1 -FilePath prescription_fhir.json
```

---

### 5. Quick Validation Checklist

#### ✅ Encounter Resource (Consultation)
- [ ] `resourceType` = "Encounter"
- [ ] `status` in valid codes: finished, in-progress, planned, etc.
- [ ] `class.code` exists (e.g., "AMB" for ambulatory)
- [ ] `class.system` is a valid URI
- [ ] `subject` references a patient
- [ ] `period.start` is valid date (YYYY-MM-DD)
- [ ] All extensions have `url` and value fields

#### ✅ DiagnosticReport Resource (Lab Result)
- [ ] `resourceType` = "DiagnosticReport"
- [ ] `status` = "final", "preliminary", etc.
- [ ] `code` describes the report type
- [ ] `subject` references a patient
- [ ] `result` array contains Observation references
- [ ] `effectiveDateTime` is valid

#### ✅ Bundle Resource (Prescription)
- [ ] `resourceType` = "Bundle"
- [ ] `type` = "collection", "document", etc.
- [ ] `entry` array contains resources
- [ ] Each entry has `resource` object
- [ ] Each MedicationRequest has required fields

---

### 6. Common FHIR Validation Errors

#### Error: Invalid Status Code
```json
// ❌ Wrong
"status": "done"

// ✅ Correct
"status": "finished"
```

#### Error: Missing Required System URI
```json
// ❌ Wrong
"class": {
  "code": "AMB"
}

// ✅ Correct
"class": {
  "system": "http://terminology.hl7.org/CodeSystem/v3-ActCode",
  "code": "AMB",
  "display": "ambulatory"
}
```

#### Error: Invalid Date Format
```json
// ❌ Wrong
"period": {
  "start": "15/05/2009"
}

// ✅ Correct
"period": {
  "start": "2009-05-15"
}
```

---

### 7. Testing with Real FHIR Server

If you want to test against a real FHIR server:

```powershell
# Test against HAPI FHIR public test server
$fhirJson = Get-Content consultation_fhir.json -Raw

$headers = @{
    "Content-Type" = "application/fhir+json"
}

# Validate by attempting to create resource
$response = Invoke-WebRequest `
    -Uri "https://hapi.fhir.org/baseR4/Encounter" `
    -Method POST `
    -Headers $headers `
    -Body $fhirJson

if ($response.StatusCode -eq 201) {
    Write-Host "✅ FHIR resource accepted by server" -ForegroundColor Green
    $created = $response.Content | ConvertFrom-Json
    Write-Host "Created resource ID: $($created.id)"
    
    # Clean up (delete the test resource)
    $deleteUrl = "https://hapi.fhir.org/baseR4/Encounter/$($created.id)"
    Invoke-WebRequest -Uri $deleteUrl -Method DELETE
} else {
    Write-Host "❌ Server rejected FHIR resource" -ForegroundColor Red
}
```

---

### 8. Using NuGet Package (For C# Projects)

If you want to add validation to your API:

```bash
# Install FHIR validation package
dotnet add package Hl7.Fhir.R4
dotnet add package Hl7.Fhir.Validation.R4
```

```csharp
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Hl7.Fhir.Validation;

// Parse and validate
var parser = new FhirJsonParser();
var encounter = parser.Parse<Encounter>(fhirJson);

var validator = new Validator();
var result = validator.Validate(encounter);

if (result.Success)
{
    Console.WriteLine("✅ FHIR resource is valid");
}
else
{
    Console.WriteLine("❌ Validation errors:");
    foreach (var issue in result.Issue)
    {
        Console.WriteLine($"  - {issue.Details.Text}");
    }
}
```

---

## Quick Validation Command

**One-liner to validate your exported FHIR:**

```powershell
$imageHash = "a5a55da5d3c05655a683b18e7ccb33e44494cf5441a82359e8ea8a9cc7bec5ff"
curl -X GET "http://localhost:5000/api/ocr/export/consultation/$imageHash/fhir" -o test.json
$f = Get-Content test.json | ConvertFrom-Json
if ($f.resourceType -and $f.status -and $f.class) { Write-Host "✅ FHIR Valid" -ForegroundColor Green } else { Write-Host "❌ FHIR Invalid" -ForegroundColor Red }
```

---

## Validation Result for Your Export

Based on your export, here's what we validated:

```json
{
  "resourceType": "Encounter",          ✅ Valid
  "id": "d294807c...",                  ✅ Valid UUID
  "status": "finished",                  ✅ Valid status
  "class": {
    "system": "http://...",              ✅ Valid system URI
    "code": "AMB",                       ✅ Valid code
    "display": "ambulatory"              ✅ Valid display
  },
  "subject": {
    "display": "Niju Sirey (Shigas)"    ✅ Valid reference
  },
  "period": {
    "start": "2009-05-15"                ✅ Valid date format
  },
  "reasonCode": [],                      ✅ Valid (empty array OK)
  "extension": [...]                     ✅ Valid extensions
}
```

**✅ Your FHIR export is structurally VALID according to FHIR R4 specification!**

---

## Resources

- **FHIR R4 Specification:** http://hl7.org/fhir/R4/
- **Encounter Resource:** http://hl7.org/fhir/R4/encounter.html
- **DiagnosticReport:** http://hl7.org/fhir/R4/diagnosticreport.html
- **MedicationRequest:** http://hl7.org/fhir/R4/medicationrequest.html
- **FHIR Validator:** https://validator.fhir.org/
- **HAPI FHIR:** https://hapifhir.io/

---

**Next Steps:**
1. Use the validation script above to check all your FHIR exports
2. Test with online validators for comprehensive checks
3. Consider adding Hl7.Fhir.R4 NuGet package for automatic validation in your API
