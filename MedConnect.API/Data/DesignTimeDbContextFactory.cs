using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MedConnect.API.Data;

/// <summary>
/// Used by `dotnet ef` at design time (migrations add/script/database update).
/// Honors the same Database:Provider switch as Program.cs, reading configuration
/// from appsettings.json + user-secrets + environment variables so the CLI sees
/// exactly what the app sees.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MedConnectDbContext>
{
    public MedConnectDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<DesignTimeDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var provider = configuration["Database:Provider"] ?? "SqlServer";
        var optionsBuilder = new DbContextOptionsBuilder<MedConnectDbContext>();

        if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        {
            optionsBuilder.UseNpgsql(
                configuration.GetConnectionString("Postgres"),
                o => o.UseNetTopologySuite());
        }
        else
        {
            optionsBuilder.UseSqlServer(
                configuration.GetConnectionString("SqlServer"),
                o => o.UseNetTopologySuite());
        }

        return new MedConnectDbContext(optionsBuilder.Options);
    }
}
