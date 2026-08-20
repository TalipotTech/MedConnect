using System.Data;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace MedConnect.API.Data;

/// <summary>
/// Single place the Dapper repositories get their connections from, honoring the
/// same Database:Provider switch as EF in Program.cs. Previously every repository
/// read ConnectionStrings:SqlServer and built a SqlConnection on its own.
/// </summary>
public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
    bool IsPostgres { get; }
    SqlDialect Dialect { get; }
}

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        IsPostgres = provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase);

        var name = IsPostgres ? "Postgres" : "SqlServer";
        _connectionString = configuration.GetConnectionString(name)
            ?? throw new InvalidOperationException($"{name} connection string not found");

        Dialect = new SqlDialect(IsPostgres);
    }

    public bool IsPostgres { get; }
    public SqlDialect Dialect { get; }

    public IDbConnection CreateConnection() =>
        IsPostgres ? new NpgsqlConnection(_connectionString) : new SqlConnection(_connectionString);
}

/// <summary>
/// The few SQL fragments that differ between SQL Server and PostgreSQL/PostGIS.
/// Everything else in the Dapper repositories is written portably: double-quoted
/// PascalCase identifiers (valid on both — SQL Server connections default to
/// QUOTED_IDENTIFIER ON), UTC timestamps passed as parameters instead of
/// GETUTCDATE()/now(), booleans as parameters instead of 1/0 literals, and
/// standard OFFSET ... FETCH pagination.
/// </summary>
public class SqlDialect
{
    private readonly bool _pg;

    public SqlDialect(bool isPostgres) => _pg = isPostgres;

    /// <summary>geography point from @Latitude/@Longitude parameters (SRID 4326).</summary>
    public string GeographyPoint => _pg
        ? "ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography"
        : "geography::Point(@Latitude, @Longitude, 4326)";

    /// <summary>Latitude of a geography column.</summary>
    public string Lat(string column) => _pg ? $"ST_Y({column}::geometry)" : $"{column}.Lat";

    /// <summary>Longitude of a geography column.</summary>
    public string Lng(string column) => _pg ? $"ST_X({column}::geometry)" : $"{column}.Long";

    /// <summary>Distance in meters between a geography column and the @Latitude/@Longitude point.</summary>
    public string DistanceMeters(string column) => _pg
        ? $"ST_Distance({column}, {GeographyPoint})"
        : $"{column}.STDistance({GeographyPoint})";

    /// <summary>Append to an INSERT to return the generated int identity.</summary>
    public string ReturnInsertedId(string idColumn = "\"Id\"") => _pg
        ? $" RETURNING {idColumn}"
        : $"; SELECT CAST(SCOPE_IDENTITY() AS INT)";
}
