# Apply-Migration.ps1
# Script to apply EF Core migrations via ADO.NET instead of dotnet ef

param(
    [string]$Server = "127.0.0.1,51433",
    [string]$Database = "medconnect",
    [string]$ScriptPath = ".\database_update.sql"
)

Write-Host "📦 Applying database migration..." -ForegroundColor Cyan
Write-Host "Server: $Server" -ForegroundColor Gray
Write-Host "Database: $Database" -ForegroundColor Gray

try {
    # Load SQL script
    if (-not (Test-Path $ScriptPath)) {
        throw "Migration script not found: $ScriptPath"
    }
    
    $sqlScript = Get-Content $ScriptPath -Raw
    Write-Host "✅ Loaded migration script ($([Math]::Round($sqlScript.Length/1KB, 2)) KB)" -ForegroundColor Green
    
    # Build connection string with Cloud SQL Proxy settings
    $connectionString = "Server=$Server;Database=$Database;User ID=sqlserver;Password=Talipot@123;TrustServerCertificate=True;Encrypt=False;Connection Timeout=60"
    
    # Split script by GO statements
    $batches = $sqlScript -split '\r?\nGO\r?\n' | Where-Object { $_.Trim() -ne '' }
    Write-Host "📋 Found $($batches.Count) SQL batches to execute" -ForegroundColor Cyan
    
    # Create connection
    Add-Type -AssemblyName System.Data.SqlClient
    $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    
    Write-Host "🔌 Connecting to database..." -ForegroundColor Cyan
    $connection.Open()
    Write-Host "✅ Connected successfully!" -ForegroundColor Green
    
    # Execute each batch
    $batchNum = 0
    foreach ($batch in $batches) {
        $batchNum++
        $trimmedBatch = $batch.Trim()
        if ($trimmedBatch -eq '') { continue }
        
        Write-Host "⚡ Executing batch $batchNum/$($batches.Count)..." -ForegroundColor Yellow
        
        $command = $connection.CreateCommand()
        $command.CommandText = $trimmedBatch
        $command.CommandTimeout = 300
        
        try {
            $rowsAffected = $command.ExecuteNonQuery()
            Write-Host "   ✅ Batch $batchNum completed ($rowsAffected rows affected)" -ForegroundColor Green
        }
        catch {
            Write-Host "   ❌ Batch $batchNum failed: $($_.Exception.Message)" -ForegroundColor Red
            throw
        }
        finally {
            $command.Dispose()
        }
    }
    
    $connection.Close()
    Write-Host ""
    Write-Host "🎉 Migration applied successfully!" -ForegroundColor Green
    Write-Host ""
}
catch {
    Write-Host ""
    Write-Host "❌ Migration failed!" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Stack trace:" -ForegroundColor Gray
    Write-Host $_.Exception.StackTrace -ForegroundColor Gray
    exit 1
}
finally {
    if ($connection -and $connection.State -eq 'Open') {
        $connection.Close()
        Write-Host "🔌 Connection closed" -ForegroundColor Gray
    }
}
