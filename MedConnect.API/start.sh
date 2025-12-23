#!/bin/bash
set -e

# Start Cloud SQL Proxy in the background for SQL Server
if [ -n "$DB_INSTANCE_CONNECTION_NAME" ]; then
    echo "Starting Cloud SQL Proxy for instance: $DB_INSTANCE_CONNECTION_NAME"
    /usr/local/bin/cloud_sql_proxy -instances="${DB_INSTANCE_CONNECTION_NAME}=tcp:1433" &
    
    # Wait a bit for the proxy to initialize
    sleep 5
fi

# Start the .NET application
echo "Starting MedConnect API..."
exec dotnet MedConnect.API.dll
