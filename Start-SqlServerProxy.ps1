# Start-SqlServerProxy.ps1
# Script to start Cloud SQL Proxy for SQL Server database

param(
    [Parameter(Mandatory=$false)]
    [int]$Port = 51433,
    
    [Parameter(Mandatory=$false)]
    [string]$InstanceName = "booming-being-472504-s5:us-central1:medconnect-sqlserver-db"
)

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host " MedConnect SQL Server Proxy Starter" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Check if cloud-sql-proxy exists
$proxyPath = ".\cloud-sql-proxy.exe"
if (-not (Test-Path $proxyPath)) {
    Write-Host "ERROR: cloud-sql-proxy.exe not found!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please download Cloud SQL Proxy from:" -ForegroundColor Yellow
    Write-Host "https://cloud.google.com/sql/docs/sqlserver/sql-proxy" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "For Windows (64-bit), run:" -ForegroundColor Yellow
    Write-Host "curl -o cloud-sql-proxy.exe https://storage.googleapis.com/cloud-sql-connectors/cloud-sql-proxy/v2.8.0/cloud-sql-proxy.x64.exe" -ForegroundColor Green
    exit 1
}

Write-Host "Configuration:" -ForegroundColor Yellow
Write-Host "  Instance: $InstanceName" -ForegroundColor White
Write-Host "  Port: $Port" -ForegroundColor White
Write-Host "  Database: medconnect" -ForegroundColor White
Write-Host "  Username: sqlserver" -ForegroundColor White
Write-Host ""

Write-Host "Starting Cloud SQL Proxy..." -ForegroundColor Green
Write-Host "Press Ctrl+C to stop the proxy" -ForegroundColor Yellow
Write-Host ""

# Start the proxy
try {
    & $proxyPath --port $Port $InstanceName
}
catch {
    Write-Host "ERROR: Failed to start Cloud SQL Proxy" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
