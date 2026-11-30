using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WebAPI.Data;

namespace WebAPI.Tests;

public sealed class ApiFactory : WebApplicationFactory<AppDbContext>
{
    private readonly SqliteConnection _database;
    private readonly Action<IConfigurationBuilder>? _configureAppConfiguration;

    public ApiFactory()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Guid.NewGuid().ToString("N"),
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            Pooling = false
        };

        // Keep the database alive while each request uses its own connection.
        _database = new SqliteConnection(connectionString.ToString());
        _database.Open();
    }

    internal ApiFactory(Action<IConfigurationBuilder> configureAppConfiguration) : this()
    {
        _configureAppConfiguration = configureAppConfiguration;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => _configureAppConfiguration?.Invoke(configuration));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_database.ConnectionString));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            await base.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            await _database.DisposeAsync().ConfigureAwait(false);
        }
    }
}
