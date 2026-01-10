# Make GCS bucket objects publicly accessible
param(
    [string]$BucketName = "medconnect-images-dev"
)

Write-Host "Configuring public access for bucket: $BucketName" -ForegroundColor Cyan
Write-Host ""

try {
    Write-Host "Adding public read access via IAM policy..." -ForegroundColor Yellow
    
    # Add allUsers as Storage Object Viewer
    gcloud storage buckets add-iam-policy-binding "gs://$BucketName" `
        --member=allUsers `
        --role=roles/storage.objectViewer `
        2>&1 | Out-String | Write-Host
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "`n✓ Successfully added public read access to bucket!" -ForegroundColor Green
        Write-Host "All objects in gs://$BucketName are now publicly readable" -ForegroundColor Cyan
    } else {
        Write-Host "`n✗ Failed to add IAM policy binding" -ForegroundColor Red
    }
}
catch {
    Write-Host "✗ Error: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`nVerify at: https://console.cloud.google.com/storage/browser/$BucketName" -ForegroundColor Gray
