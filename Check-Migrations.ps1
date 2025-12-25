# Check-Migrations.ps1
# Check which migrations have been applied

$connectionString = "Server=127.0.0.1,51433;Database=medconnect;User ID=sqlserver;Password=Talipot@123;TrustServerCertificate=True;Encrypt=False;Connection Timeout=60"

try {
    Add-Type -AssemblyName System.Data
    $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    $connection.Open()
    Write-Host "✅ Connected to database" -ForegroundColor Green
    
    # Check if migration history table exists
    $checkTableCmd = $connection.CreateCommand()
    $checkTableCmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = '__EFMigrationsHistory'"
    $tableExists = $checkTableCmd.ExecuteScalar()
    
    if ($tableExists -eq 0) {
        Write-Host "⚠️  Migration history table doesn't exist yet" -ForegroundColor Yellow
    } else {
        Write-Host "📋 Applied migrations:" -ForegroundColor Cyan
        
        $cmd = $connection.CreateCommand()
        $cmd.CommandText = "SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId"
        $reader = $cmd.ExecuteReader()
        
        $count = 0
        while ($reader.Read()) {
            $count++
            Write-Host "  $count. $($reader['MigrationId']) (EF $($reader['ProductVersion']))" -ForegroundColor White
        }
        $reader.Close()
        
        if ($count -eq 0) {
            Write-Host "  (No migrations applied yet)" -ForegroundColor Gray
        }
    }
    
    # Check if Provider tables exist
    Write-Host ""
    Write-Host "📦 Provider infrastructure tables:" -ForegroundColor Cyan
    
    $providerTables = @('providers', 'provider_patient_links', 'prescription_refs', 'otp_verifications', 'audit_logs')
    foreach ($table in $providerTables) {
        $checkCmd = $connection.CreateCommand()
        $checkCmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = '$table'"
        $exists = $checkCmd.ExecuteScalar()
        
        if ($exists -gt 0) {
            Write-Host "  ✅ $table" -ForegroundColor Green
        } else {
            Write-Host "  ❌ $table (missing)" -ForegroundColor Red
        }
    }
    
    $connection.Close()
}
catch {
    Write-Host "❌ Error: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
