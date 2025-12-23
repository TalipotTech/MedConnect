# Test-SqlServerConnection.ps1
# Script to test SQL Server database connection

param(
    [Parameter(Mandatory=$false)]
    [string]$Server = "127.0.0.1,51433",
    
    [Parameter(Mandatory=$false)]
    [string]$Database = "medconnect",
    
    [Parameter(Mandatory=$false)]
    [string]$Username = "sqlserver",
    
    [Parameter(Mandatory=$false)]
    [string]$Password = "DevServer@123"
)

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host " SQL Server Connection Test" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "Testing connection to:" -ForegroundColor Yellow
Write-Host "  Server: $Server" -ForegroundColor White
Write-Host "  Database: $Database" -ForegroundColor White
Write-Host "  Username: $Username" -ForegroundColor White
Write-Host ""

# Build connection string
$connectionString = "Server=$Server;Database=$Database;User Id=$Username;Password=$Password;TrustServerCertificate=true;Encrypt=true;Connection Timeout=30;"

try {
    Write-Host "Attempting to connect..." -ForegroundColor Yellow
    
    # Load SQL Client assembly
    Add-Type -AssemblyName "System.Data"
    
    # Create connection
    $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    $connection.Open()
    
    Write-Host "✓ Connection successful!" -ForegroundColor Green
    Write-Host ""
    
    # Get server version
    $command = $connection.CreateCommand()
    $command.CommandText = "SELECT @@VERSION AS Version"
    $reader = $command.ExecuteReader()
    
    if ($reader.Read()) {
        Write-Host "Server Information:" -ForegroundColor Yellow
        Write-Host $reader["Version"] -ForegroundColor White
    }
    $reader.Close()
    
    Write-Host ""
    
    # Check if database exists
    $command = $connection.CreateCommand()
    $command.CommandText = "SELECT name FROM sys.databases WHERE name = @dbName"
    $parameter = $command.Parameters.AddWithValue("@dbName", $Database)
    $reader = $command.ExecuteReader()
    
    if ($reader.Read()) {
        Write-Host "✓ Database '$Database' exists" -ForegroundColor Green
    }
    else {
        Write-Host "✗ Database '$Database' does not exist" -ForegroundColor Red
        Write-Host "  Create it using: CREATE DATABASE $Database" -ForegroundColor Yellow
    }
    $reader.Close()
    
    Write-Host ""
    
    # List tables (if database exists)
    $command = $connection.CreateCommand()
    $command.CommandText = @"
SELECT 
    TABLE_SCHEMA,
    TABLE_NAME,
    TABLE_TYPE
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_SCHEMA, TABLE_NAME
"@
    
    $reader = $command.ExecuteReader()
    $tableCount = 0
    
    Write-Host "Tables in database:" -ForegroundColor Yellow
    while ($reader.Read()) {
        $tableCount++
        Write-Host "  $($reader['TABLE_SCHEMA']).$($reader['TABLE_NAME'])" -ForegroundColor White
    }
    $reader.Close()
    
    if ($tableCount -eq 0) {
        Write-Host "  No tables found. Run migrations to create schema." -ForegroundColor Yellow
        Write-Host "  Command: dotnet ef database update" -ForegroundColor Green
    }
    else {
        Write-Host "  Total: $tableCount tables" -ForegroundColor Cyan
    }
    
    $connection.Close()
    
    Write-Host ""
    Write-Host "===========================================" -ForegroundColor Cyan
    Write-Host " Connection Test Complete" -ForegroundColor Green
    Write-Host "===========================================" -ForegroundColor Cyan
}
catch {
    Write-Host ""
    Write-Host "✗ Connection failed!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error Details:" -ForegroundColor Yellow
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
    Write-Host "Troubleshooting:" -ForegroundColor Yellow
    Write-Host "1. Ensure Cloud SQL Proxy is running" -ForegroundColor White
    Write-Host "   Run: .\Start-SqlServerProxy.ps1" -ForegroundColor Green
    Write-Host ""
    Write-Host "2. Verify connection details" -ForegroundColor White
    Write-Host "   Server: $Server" -ForegroundColor White
    Write-Host "   Database: $Database" -ForegroundColor White
    Write-Host "   Username: $Username" -ForegroundColor White
    Write-Host ""
    Write-Host "3. Check GCP SQL Server instance status" -ForegroundColor White
    Write-Host "   gcloud sql instances describe medconnect-sqlserver-db" -ForegroundColor Green
    Write-Host ""
    
    exit 1
}
