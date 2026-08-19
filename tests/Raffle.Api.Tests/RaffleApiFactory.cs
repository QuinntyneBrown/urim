using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Hosting;

namespace Raffle.Api.Tests;

/// <summary>
/// Boots the real application against a per-run SQL Server LocalDB database
/// (migrations apply on startup) with a test-injected event PIN.
/// </summary>
public class RaffleApiFactory : WebApplicationFactory<Program>
{
    public const string TestPin = "246810";

    public string DatabaseName { get; } = $"Raffle_Test_{Guid.NewGuid():N}";

    public string ConnectionString =>
        $@"Server=(localdb)\MSSQLLocalDB;Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Raffle", ConnectionString);
        builder.UseSetting("EventPin", TestPin);
        builder.UseSetting("ApplyMigrationsOnStartup", "true");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        try
        {
            using var connection = new SqlConnection(
                @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                $"IF DB_ID('{DatabaseName}') IS NOT NULL BEGIN " +
                $"ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{DatabaseName}]; END";
            command.ExecuteNonQuery();
        }
        catch
        {
            // Best-effort cleanup; an orphaned test database is harmless.
        }
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<RaffleApiFactory>;
