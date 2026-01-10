# Make refinement images in GCS bucket publicly accessible
param(
    [string]$BucketName = "medconnect-images-dev"
)

Write-Host "Making refinement images public in bucket: $BucketName" -ForegroundColor Cyan

# Get all refinement images
$objects = gcloud storage objects list "gs://$BucketName/refinements/" --format="value(name)"

$count = 0
$errors = 0

foreach ($object in $objects) {
    if ([string]::IsNullOrWhiteSpace($object)) { continue }
    
    try {
        Write-Host "Processing: $object" -ForegroundColor Gray
        gcloud storage objects update "gs://$BucketName/$object" --add-acl-grant=entity=allUsers,role=READER
        $count++
        Write-Host "✓ Made public: $object" -ForegroundColor Green
    }
    catch {
        Write-Host "✗ Failed: $object - $($_.Exception.Message)" -ForegroundColor Red
        $errors++
    }
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Summary:" -ForegroundColor Yellow
Write-Host "  Successfully updated: $count images" -ForegroundColor Green
Write-Host "  Errors: $errors" -ForegroundColor $(if ($errors -gt 0) { "Red" } else { "Green" })
Write-Host "========================================`n" -ForegroundColor Cyan
