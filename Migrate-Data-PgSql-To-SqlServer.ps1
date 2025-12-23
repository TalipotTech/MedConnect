# Migrate-Data-PgSql-To-SqlServer.ps1
# Script to migrate data from PostgreSQL to SQL Server

param(
    [Parameter(Mandatory=$false)]
    [string]$PgHost = "127.0.0.1",
    
    [Parameter(Mandatory=$false)]
    [int]$PgPort = 5433,
    
    [Parameter(Mandatory=$false)]
    [string]$PgDatabase = "medconnect",
    
    [Parameter(Mandatory=$false)]
    [string]$PgUsername = "medconnect_user",
    
    [Parameter(Mandatory=$false)]
    [string]$PgPassword = "DevUser@123",
    
    [Parameter(Mandatory=$false)]
    [string]$SqlHost = "127.0.0.1,51433",
    
    [Parameter(Mandatory=$false)]
    [string]$SqlDatabase = "medconnect",
    
    [Parameter(Mandatory=$false)]
    [string]$SqlUsername = "sqlserver",
    
    [Parameter(Mandatory=$false)]
    [string]$SqlPassword = "Talipot@123"
)

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host " MedConnect Data Migration Tool" -ForegroundColor Cyan
Write-Host " PostgreSQL → SQL Server" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Check if Npgsql is available
try {
    Add-Type -Path "$PWD\MedConnect.API\bin\Debug\net8.0\Npgsql.dll" -ErrorAction Stop
    Write-Host "✓ PostgreSQL driver loaded" -ForegroundColor Green
}
catch {
    Write-Host "✗ Failed to load Npgsql driver" -ForegroundColor Red
    Write-Host "Please ensure the API has been built: dotnet build" -ForegroundColor Yellow
    exit 1
}

Write-Host "✓ SQL Server driver available" -ForegroundColor Green
Write-Host ""

# Connection strings
$pgConnectionString = "Host=$PgHost;Port=$PgPort;Database=$PgDatabase;Username=$PgUsername;Password=$PgPassword"
$sqlConnectionString = "Server=$SqlHost;Database=$SqlDatabase;User Id=$SqlUsername;Password=$SqlPassword;TrustServerCertificate=true;Encrypt=true;"

Write-Host "Source: PostgreSQL at $PgHost`:$PgPort" -ForegroundColor Yellow
Write-Host "Target: SQL Server at $SqlHost" -ForegroundColor Yellow
Write-Host ""

# Tables in dependency order
$tables = @(
    @{Name="users"; HasGeography=$false; HasArray=$false},
    @{Name="doctors"; HasGeography=$true; HasArray=$false; GeoColumns=@("clinic_location")},
    @{Name="patients"; HasGeography=$true; HasArray=$false; GeoColumns=@("location")},
    @{Name="consultations"; HasGeography=$false; HasArray=$true; ArrayColumns=@("summary_tags")},
    @{Name="prescriptions"; HasGeography=$false; HasArray=$false},
    @{Name="pharmacies"; HasGeography=$true; HasArray=$false; GeoColumns=@("location")},
    @{Name="labs"; HasGeography=$true; HasArray=$true; GeoColumns=@("location"); ArrayColumns=@("services_offered")},
    @{Name="lab_results"; HasGeography=$false; HasArray=$false},
    @{Name="data_access_grants"; HasGeography=$false; HasArray=$false},
    @{Name="delivery_agents"; HasGeography=$true; HasArray=$false; GeoColumns=@("current_location")},
    @{Name="deliveries"; HasGeography=$true; HasArray=$false; GeoColumns=@("delivery_location")}
)

try {
    # Connect to PostgreSQL
    Write-Host "Connecting to PostgreSQL..." -ForegroundColor Yellow
    $pgConn = New-Object Npgsql.NpgsqlConnection($pgConnectionString)
    $pgConn.Open()
    Write-Host "✓ Connected to PostgreSQL" -ForegroundColor Green
    Write-Host ""
    
    # Connect to SQL Server
    Write-Host "Connecting to SQL Server..." -ForegroundColor Yellow
    $sqlConn = New-Object System.Data.SqlClient.SqlConnection($sqlConnectionString)
    $sqlConn.Open()
    Write-Host "✓ Connected to SQL Server" -ForegroundColor Green
    Write-Host ""
    
    $totalRecords = 0
    
    foreach ($table in $tables) {
        $tableName = $table.Name
        Write-Host "Processing table: $tableName" -ForegroundColor Cyan
        
        # Count records in source
        $pgCountCmd = $pgConn.CreateCommand()
        $pgCountCmd.CommandText = "SELECT COUNT(*) FROM $tableName"
        $count = $pgCountCmd.ExecuteScalar()
        
        if ($count -eq 0) {
            Write-Host "  No records to migrate" -ForegroundColor Gray
            Write-Host ""
            continue
        }
        
        Write-Host "  Found $count records" -ForegroundColor White
        
        # Get data from PostgreSQL
        $pgCmd = $pgConn.CreateCommand()
        
        if ($table.HasGeography) {
            # Build SELECT with ST_AsText for geography columns
            $selectColumns = @()
            $pgSchemaCmd = $pgConn.CreateCommand()
            $pgSchemaCmd.CommandText = @"
SELECT column_name 
FROM information_schema.columns 
WHERE table_name = '$tableName' 
ORDER BY ordinal_position
"@
            $schemaReader = $pgSchemaCmd.ExecuteReader()
            $allColumns = @()
            while ($schemaReader.Read()) {
                $allColumns += $schemaReader["column_name"]
            }
            $schemaReader.Close()
            
            foreach ($col in $allColumns) {
                if ($table.GeoColumns -contains $col) {
                    $selectColumns += "ST_AsText($col) as $col"
                }
                else {
                    $selectColumns += $col
                }
            }
            $pgCmd.CommandText = "SELECT $($selectColumns -join ', ') FROM $tableName"
        }
        else {
            $pgCmd.CommandText = "SELECT * FROM $tableName"
        }
        
        $reader = $pgCmd.ExecuteReader()
        
        # Get column info
        $schemaTable = $reader.GetSchemaTable()
        $columns = @()
        foreach ($row in $schemaTable.Rows) {
            $columns += $row["ColumnName"]
        }
        
        $inserted = 0
        
        # Disable identity insert if table has id column
        if ($columns -contains "id") {
            $sqlIdentityCmd = $sqlConn.CreateCommand()
            $sqlIdentityCmd.CommandText = "SET IDENTITY_INSERT $tableName ON"
            $sqlIdentityCmd.ExecuteNonQuery() | Out-Null
        }
        
        while ($reader.Read()) {
            $values = @{}
            
            foreach ($col in $columns) {
                $value = $reader[$col]
                
                if ($value -is [DBNull]) {
                    $values[$col] = [DBNull]::Value
                }
                elseif ($table.HasArray -and $table.ArrayColumns -contains $col) {
                    # Convert PostgreSQL array to JSON
                    if ($value -ne $null) {
                        $arrayValue = $value -as [Array]
                        if ($arrayValue) {
                            $values[$col] = ConvertTo-Json @($arrayValue) -Compress
                        }
                        else {
                            $values[$col] = "[]"
                        }
                    }
                    else {
                        $values[$col] = "[]"
                    }
                }
                elseif ($table.HasGeography -and $table.GeoColumns -contains $col) {
                    # Convert WKT to SQL Server geography
                    if ($value -ne $null -and $value -ne "") {
                        $values[$col] = "geography::STGeomFromText('$value', 4326)"
                    }
                    else {
                        $values[$col] = [DBNull]::Value
                    }
                }
                else {
                    $values[$col] = $value
                }
            }
            
            # Build INSERT statement
            $columnList = ($columns | ForEach-Object { "[$_]" }) -join ", "
            $paramList = ($columns | ForEach-Object { "@$_" }) -join ", "
            
            # Handle geography columns differently
            if ($table.HasGeography) {
                $valuesList = @()
                foreach ($col in $columns) {
                    if ($table.GeoColumns -contains $col -and $values[$col] -ne [DBNull]::Value) {
                        $valuesList += $values[$col]  # Already formatted as geography::STGeomFromText
                    }
                    else {
                        $valuesList += "@$col"
                    }
                }
                $insertSql = "INSERT INTO $tableName ($columnList) VALUES ($($valuesList -join ', '))"
            }
            else {
                $insertSql = "INSERT INTO $tableName ($columnList) VALUES ($paramList)"
            }
            
            $sqlCmd = $sqlConn.CreateCommand()
            $sqlCmd.CommandText = $insertSql
            
            # Add parameters
            foreach ($col in $columns) {
                if ($table.HasGeography -and $table.GeoColumns -contains $col -and $values[$col] -ne [DBNull]::Value) {
                    # Skip - already in SQL
                    continue
                }
                
                $param = $sqlCmd.Parameters.AddWithValue("@$col", $values[$col])
                
                # Handle specific types
                if ($table.HasArray -and $table.ArrayColumns -contains $col) {
                    $param.SqlDbType = [System.Data.SqlDbType]::NVarChar
                }
            }
            
            try {
                $sqlCmd.ExecuteNonQuery() | Out-Null
                $inserted++
            }
            catch {
                Write-Host "  Error inserting record: $($_.Exception.Message)" -ForegroundColor Red
            }
        }
        
        $reader.Close()
        
        # Re-enable identity insert
        if ($columns -contains "id") {
            $sqlIdentityCmd = $sqlConn.CreateCommand()
            $sqlIdentityCmd.CommandText = "SET IDENTITY_INSERT $tableName OFF"
            $sqlIdentityCmd.ExecuteNonQuery() | Out-Null
        }
        
        Write-Host "  ✓ Migrated $inserted records" -ForegroundColor Green
        $totalRecords += $inserted
        Write-Host ""
    }
    
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host " Migration Complete!" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host "Total records migrated: $totalRecords" -ForegroundColor White
    Write-Host ""
    
}
catch {
    Write-Host ""
    Write-Host "✗ Migration failed!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
    Write-Host $_.ScriptStackTrace -ForegroundColor Yellow
    exit 1
}
finally {
    if ($pgConn) { $pgConn.Close() }
    if ($sqlConn) { $sqlConn.Close() }
}

Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Verify data in SQL Server" -ForegroundColor White
Write-Host "   .\Test-SqlServerConnection.ps1" -ForegroundColor Green
Write-Host ""
Write-Host "2. Start the API" -ForegroundColor White
Write-Host "   cd MedConnect.API" -ForegroundColor Green
Write-Host "   dotnet run" -ForegroundColor Green
Write-Host ""
