using System;
using System.Data;
using System.Text.Json;
using Npgsql;
using Microsoft.Data.SqlClient;
using NetTopologySuite.IO;

namespace DataMigration
{
    class Program
    {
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
                new { Name = "consultations", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = true, ArrayColumns = new[] { "summary_tags" } },
                new { Name = "prescriptions", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "pharmacies", HasGeo = true, GeoColumns = new[] { "location" }, HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "labs", HasGeo = true, GeoColumns = new[] { "location" }, HasArray = true, ArrayColumns = new[] { "services_offered" } },
                new { Name = "lab_results", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "data_access_grants", HasGeo = false, GeoColumns = Array.Empty<string>(), HasArray = false, ArrayColumns = Array.Empty<string>() },
                new { Name = "delivery_agents", HasGeo = true, GeoColumns = new[] { "current_location" }, HasArray = false, ArrayColumns = Array.Empty<string>() },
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

                    // Get columns
                    var columns = new List<string>();
                    using (var schemaCmd = pgConn.CreateCommand())
                    {
                        schemaCmd.CommandText = $@"
                            SELECT column_name 
                            FROM information_schema.columns 
                            WHERE table_name = '{table.Name}' 
                            ORDER BY ordinal_position";

                        using var schemaReader = schemaCmd.ExecuteReader();
                        while (schemaReader.Read())
                        {
                            columns.Add(schemaReader.GetString(0));
                        }
                    }

                    // Build SELECT query
                    var selectColumns = new List<string>();
                    foreach (var col in columns)
                    {
                        if (table.HasGeo && table.GeoColumns.Contains(col))
                        {
                            selectColumns.Add($"ST_AsText({col}) as {col}");
                        }
                        else
                        {
                            selectColumns.Add(col);
                        }
                    }

                    using var selectCmd = pgConn.CreateCommand();
                    selectCmd.CommandText = $"SELECT {string.Join(", ", selectColumns)} FROM {table.Name}";

                    // Enable identity insert if needed
                    if (columns.Contains("id"))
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
                                var value = reader.GetValue(i);

                                if (value == DBNull.Value)
                                {
                                    values[col] = DBNull.Value;
                                }
                                else if (table.HasArray && table.ArrayColumns.Contains(col))
                                {
                                    // Convert array to JSON
                                    var array = value as string[] ?? Array.Empty<string>();
                                    values[col] = JsonSerializer.Serialize(array);
                                }
                                else if (table.HasGeo && table.GeoColumns.Contains(col))
                                {
                                    // Keep as WKT string for now
                                    values[col] = value;
                                }
                                else
                                {
                                    values[col] = value;
                                }
                            }

                            // Build INSERT
                            var columnList = string.Join(", ", columns.Select(c => $"[{c}]"));
                            var paramList = new List<string>();

                            foreach (var col in columns)
                            {
                                if (table.HasGeo && table.GeoColumns.Contains(col) && values[col] != DBNull.Value)
                                {
                                    paramList.Add($"geography::STGeomFromText(@{col}, 4326)");
                                }
                                else
                                {
                                    paramList.Add($"@{col}");
                                }
                            }

                            var insertSql = $"INSERT INTO {table.Name} ({columnList}) VALUES ({string.Join(", ", paramList)})";

                            using var insertCmd = sqlConn.CreateCommand();
                            insertCmd.CommandText = insertSql;

                            foreach (var col in columns)
                            {
                                insertCmd.Parameters.AddWithValue($"@{col}", values[col]);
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

                    // Disable identity insert
                    if (columns.Contains("id"))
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
