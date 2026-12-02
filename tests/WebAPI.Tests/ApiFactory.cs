using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WebAPI.Data;
using WebAPI.Services;
using WebAPI.Services.Interfaces;

namespace WebAPI.Tests;

public sealed class ApiFactory : WebApplicationFactory<AppDbContext>
{
    private readonly SqliteConnection _database;
    private readonly Action<IConfigurationBuilder>? _configureAppConfiguration;
    private readonly string _environment = "Testing";
    private readonly bool _clearDefaultConfiguration;
    private readonly string _jwtKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private readonly Lazy<DirectoryInfo> _temporaryWebRoot =
        new(() => Directory.CreateTempSubdirectory("foodguide-tests-"));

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

    internal ApiFactory(Action<IConfigurationBuilder> configureAppConfiguration, string environment = "Testing",
        bool clearDefaultConfiguration = false) : this()
    {
        _configureAppConfiguration = configureAppConfiguration;
        _environment = environment;
        _clearDefaultConfiguration = clearDefaultConfiguration;
    }

    internal AppDbContext OpenDatabaseContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite(_database.ConnectionString).Options);

    internal string TemporaryWebRoot => _temporaryWebRoot.Value.FullName;

    internal string AudioCacheDirectory => Path.Combine(TemporaryWebRoot, "audio", "tts-cache");

    internal WebApplicationFactory<AppDbContext> WithSpeechProvider(
        HttpMessageHandler handler, string? subscriptionKey = "mock-speech-key")
    {
        return WithWebHostBuilder(builder =>
        {
            builder.UseWebRoot(TemporaryWebRoot);
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient(AzureSpeechProvider.ClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
                services.AddSingleton<ITtsProvider>(services => new AzureSpeechProvider(
                    services.GetRequiredService<IHttpClientFactory>(),
                    "eastasia",
                    subscriptionKey,
                    services.GetRequiredService<ILogger<AzureSpeechProvider>>()));
            });
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureLogging(logging => logging.ClearProviders().AddConsole());
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            if (_clearDefaultConfiguration)
            {
                configuration.Sources.Clear();
            }

            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = _jwtKey,
                ["Jwt:Issuer"] = "FoodGuide.Tests",
                ["Jwt:Audience"] = "FoodGuide.Tests.Client",
                ["Jwt:LifetimeMinutes"] = "480",
                ["AzureTts:Key"] = null,
                ["SeedAdmin:Username"] = null,
                ["SeedAdmin:Password"] = null
            });
            _configureAppConfiguration?.Invoke(configuration);
        });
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
            if (_temporaryWebRoot.IsValueCreated)
                _temporaryWebRoot.Value.Delete(recursive: true);
        }
    }
}
