# Run-DataMigration.ps1
# Simple script to run the data migration tool

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host " MedConnect Data Migration" -ForegroundColor Cyan
Write-Host " PostgreSQL → SQL Server" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Check if both proxies are running
Write-Host "Prerequisites:" -ForegroundColor Yellow
Write-Host "1. PostgreSQL proxy running on port 5433" -ForegroundColor White
Write-Host "2. SQL Server proxy running on port 51433" -ForegroundColor White
Write-Host ""

$continue = Read-Host "Are both proxies running? (Y/N)"
if ($continue -ne 'Y' -and $continue -ne 'y') {
    Write-Host ""
    Write-Host "Please start both proxies first:" -ForegroundColor Yellow
    Write-Host "Terminal 1: .\cloud-sql-proxy.exe --port 5433 booming-being-472504-s5:asia-south1:medconnect-postgres" -ForegroundColor Green
    Write-Host "Terminal 2: .\Start-SqlServerProxy.ps1" -ForegroundColor Green
    exit 0
}

Write-Host ""
Write-Host "Building migration tool..." -ForegroundColor Yellow

cd DataMigration
dotnet build

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    cd ..
    exit 1
}

Write-Host ""
Write-Host "Starting migration..." -ForegroundColor Green
Write-Host ""

dotnet run

cd ..

Write-Host ""
Write-Host "Migration complete!" -ForegroundColor Green
Write-Host ""
Write-Host "You can now test the API with SQL Server:" -ForegroundColor Yellow
Write-Host "  cd MedConnect.API" -ForegroundColor Green
Write-Host "  dotnet run" -ForegroundColor Green
Write-Host ""
