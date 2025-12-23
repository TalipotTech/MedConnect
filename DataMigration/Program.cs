using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using Npgsql;
using Microsoft.Data.SqlClient;
using NetTopologySuite.IO;

namespace DataMigration
{
    class Program
    {
        static string ToSnakeCase(string str)
        {
            if (string.IsNullOrEmpty(str)) return str;
            
            var result = new System.Text.StringBuilder();
            result.Append(char.ToLower(str[0]));
            
            for (int i = 1; i < str.Length; i++)
            {
                if (char.IsUpper(str[i]))
                {
                    result.Append('_');
                    result.Append(char.ToLower(str[i]));
                }
                else
                {
                    result.Append(str[i]);
                }
            }
            
            return result.ToString();
        }

        static void Main(string[] args)
        {
            Console.WriteLine("==========================================");
            Console.WriteLine(" MedConnect Data Migration");
            Console.WriteLine(" PostgreSQL → SQL Server");
            Console.WriteLine("==========================================");
            Console.WriteLine();

            var pgConnectionString = "Host=127.0.0.1;Port=5433;Database=medconnect;Username=medconnect_user;Password=DevUser@123";
            var sqlConnectionString = "Server=127.0.0.1,51433;Database=medconnect;User Id=sqlserver;Password=Talipot@123;TrustServerCertificate=true;Encrypt=true;";

            var tables = new[]
            {
                new { Name = "users", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "doctors", HasGeo = true, GeoColumns = new[] { "clinic_location" }, HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "patients", HasGeo = true, GeoColumns = new[] { "location" }, HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "pharmacies", HasGeo = true, GeoColumns = new[] { "location" }, HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "labs", HasGeo = true, GeoColumns = new[] { "location" }, HasArray = true, ArrayColumns = new[] { "services_offered" } },
                new { Name = "delivery_agents", HasGeo = true, GeoColumns = new[] { "current_location" }, HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "consultations", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = true, ArrayColumns = new[] { "summary_tags" } },
                new { Name = "prescriptions", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "lab_results", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "data_access_grants", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "deliveries", HasGeo = true, GeoColumns = new[] { "delivery_location" }, HasArray = false, ArrayColumns = Array.Empty<string>() }
            };

            try
            {
                using var pgConn = new NpgsqlConnection(pgConnectionString);
                using var sqlConn = new SqlConnection(sqlConnectionString);

                pgConn.Open();
                Console.WriteLine("✓ Connected to PostgreSQL");

                sqlConn.Open();
                Console.WriteLine("✓ Connected to SQL Server");
                Console.WriteLine();

                int totalRecords = 0;

                foreach (var table in tables)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"Processing table: {table.Name}");
                    Console.ResetColor();

                    // Count records
                    using var countCmd = pgConn.CreateCommand();
                    countCmd.CommandText = $"SELECT COUNT(*) FROM {table.Name}";
                    var count = Convert.ToInt32(countCmd.ExecuteScalar());

                    if (count == 0)
                    {
                        Console.ForegroundColor = ConsoleColor.Gray;
                        Console.WriteLine("  No records to migrate");
                        Console.ResetColor();
                        Console.WriteLine();
                        continue;
                    }

                    Console.WriteLine($"  Found {count} records");

                    // Get columns - PostgreSQL might have different casing
                    var columns = new List<string>();
                    var sqlColumns = new List<string>(); // For SQL Server (PascalCase from EF)
                    
                    // First try to read actual column names from a sample query
                    using (var testCmd = pgConn.CreateCommand())
                    {
                        testCmd.CommandText = $"SELECT * FROM {table.Name} LIMIT 0";
                        using var testReader = testCmd.ExecuteReader();
                        for (int i = 0; i < testReader.FieldCount; i++)
                        {
                            var colName = testReader.GetName(i);
                            columns.Add(colName);
                            
                            // For SQL Server, ensure PascalCase
                            if (colName.Contains("_"))
                            {
                                // Convert snake_case to PascalCase
                                var parts = colName.Split('_');
                                var pascalCase = string.Join("", parts.Select(p => 
                                    char.ToUpper(p[0]) + (p.Length > 1 ? p.Substring(1) : "")));
                                sqlColumns.Add(pascalCase);
                            }
                            else
                            {
                                // Already in some case, keep for SQL Server
                                sqlColumns.Add(colName);
                            }
                        }
                    }

                    // Build SELECT query with quoted identifiers for PostgreSQL case sensitivity
                    var selectColumns = new List<string>();
                    var geoColumnIndices = new List<int>();
                    
                    for (int i = 0; i < columns.Count; i++)
                    {
                        var col = columns[i];
                        var colLower = col.ToLower().Replace("_", "");
                        
                        // Check if this is a geography column
                        var isGeoColumn = table.GeoColumns.Any(gc => 
                            gc.ToLower().Replace("_", "") == colLower);
                        
                        if (isGeoColumn)
                        {
                            selectColumns.Add($"ST_AsText(\"{col}\") as \"{col}\"");
                            geoColumnIndices.Add(i);
                        }
                        else
                        {
                            selectColumns.Add($"\"{col}\"");
                        }
                    }

                    using var selectCmd = pgConn.CreateCommand();
                    selectCmd.CommandText = $"SELECT {string.Join(", ", selectColumns)} FROM {table.Name}";
                    
                    Console.WriteLine($"  SQL: {selectCmd.CommandText}");
                    Console.WriteLine($"  Columns: {string.Join(", ", columns)}");
                    Console.WriteLine($"  SQL Columns: {string.Join(", ", sqlColumns)}");

                    // Enable identity insert if needed (check SQL Server column name)
                    if (sqlColumns.Contains("Id"))
                    {
                        using var identityCmd = sqlConn.CreateCommand();
                        identityCmd.CommandText = $"SET IDENTITY_INSERT {table.Name} ON";
                        identityCmd.ExecuteNonQuery();
                    }

                    int inserted = 0;
                    using (var reader = selectCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var values = new Dictionary<string, object>();

                            for (int i = 0; i < columns.Count; i++)
                            {
                                var col = columns[i];
                                var sqlCol = sqlColumns[i];
                                var value = reader.GetValue(i);

                                if (value == DBNull.Value)
                                {
                                    values[sqlCol] = DBNull.Value;
                                }
                                else if (table.HasArray && table.ArrayColumns.Any(ac => ac.ToLower().Replace("_", "") == col.ToLower().Replace("_", "")))
                                {
                                    // Convert array to JSON
                                    var array = value as string[] ?? Array.Empty<string>();
                                    values[sqlCol] = JsonSerializer.Serialize(array);
                                }
                                else if (geoColumnIndices.Contains(i))
                                {
                                    // Already as WKT string from ST_AsText
                                    values[sqlCol] = value;
                                }
                                else
                                {
                                    values[sqlCol] = value;
                                }
                            }

                            // Build INSERT with SQL Server column names
                            var columnList = string.Join(", ", sqlColumns.Select(c => $"[{c}]"));
                            var paramList = new List<string>();

                            for (int i = 0; i < sqlColumns.Count; i++)
                            {
                                var sqlCol = sqlColumns[i];
                                
                                if (geoColumnIndices.Contains(i) && values[sqlCol] != DBNull.Value)
                                {
                                    paramList.Add($"geography::STGeomFromText(@{sqlCol}, 4326)");
                                }
                                else
                                {
                                    paramList.Add($"@{sqlCol}");
                                }
                            }

                            var insertSql = $"INSERT INTO {table.Name} ({columnList}) VALUES ({string.Join(", ", paramList)})";

                            using var insertCmd = sqlConn.CreateCommand();
                            insertCmd.CommandText = insertSql;

                            foreach (var sqlCol in sqlColumns)
                            {
                                insertCmd.Parameters.AddWithValue($"@{sqlCol}", values[sqlCol]);
                            }

                            try
                            {
                                insertCmd.ExecuteNonQuery();
                                inserted++;
                            }
                            catch (Exception ex)
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine($"  Error: {ex.Message}");
                                Console.ResetColor();
                            }
                        }
                    }

                    // Disable identity insert (check SQL Server column name)
                    if (sqlColumns.Contains("Id"))
                    {
                        using var identityCmd = sqlConn.CreateCommand();
                        identityCmd.CommandText = $"SET IDENTITY_INSERT {table.Name} OFF";
                        identityCmd.ExecuteNonQuery();
                    }

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  ✓ Migrated {inserted} records");
                    Console.ResetColor();
                    Console.WriteLine();

                    totalRecords += inserted;
                }

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("==========================================");
                Console.WriteLine(" Migration Complete!");
                Console.WriteLine("==========================================");
                Console.ResetColor();
                Console.WriteLine($"Total records migrated: {totalRecords}");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine();
                Console.WriteLine("✗ Migration failed!");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
                Environment.Exit(1);
            }
        }
    }
}
