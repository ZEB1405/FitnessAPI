using FitnessApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FitnessApi.Tests;

/// <summary>
/// Hosts the API against a private in-memory SQLite database, so tests never touch weighttracker.db.
/// </summary>
public class FitnessApiFactory : WebApplicationFactory<Program>
{
    // The in-memory database exists for as long as this connection is open.
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<WeightTrackerContext>>();
            services.RemoveAll<DbContextOptions<WeightTrackerContext>>();
            services.AddDbContext<WeightTrackerContext>(options => options.UseSqlite(_connection));

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<WeightTrackerContext>().Database.Migrate();
        });
    }

    /// <summary>
    /// Reads the raw RecordedAt text from SQLite, bypassing EF Core and its value conversion.
    /// </summary>
    public List<string> ReadStoredRecordedAt()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT RecordedAt FROM WeightEntries ORDER BY Id";
        using var reader = command.ExecuteReader();

        var values = new List<string>();
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }
        return values;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
