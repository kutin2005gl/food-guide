using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebAPI.Data;
using WebAPI.Models.Entities;
using WebAPI.Monitoring;
using Xunit;

namespace WebAPI.Tests;

public sealed class TechnicalMonitoringTests
{
    private const string Password = "integration-test-password";

    private sealed class FakeTime(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new HttpRequestException("No network in tests.", null, status);
    }

    private sealed class OkHandler : HttpMessageHandler
    {
        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private static async Task<string> AddUserAsync(ApiFactory factory, string role = "Admin", int? poiId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var username = $"{role}-{Guid.NewGuid():N}";
        db.AdminUsers.Add(new AdminUser
        {
            Username = username, FullName = "Kiểm thử", Role = role, PoiId = poiId, CreatedAt = DateTime.UtcNow,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password, 4)
        });
        await db.SaveChangesAsync();
        return username;
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password = Password)
        => client.PostAsJsonAsync("/api/Auth/login", new { username, password });

    private static async Task<string> TokenAsync(HttpClient client, string username)
    {
        using var response = await LoginAsync(client, username);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    // The probes never touch the network in tests.
    private static WebApplicationFactory<AppDbContext> Offline(ApiFactory factory, HttpMessageHandler tiles)
        => factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient(HealthChecker.ProbeClientName).ConfigurePrimaryHttpMessageHandler(() => tiles);
        }));

    [Fact]
    public async Task LoginIsRefusedWithTooManyRequestsAfterFiveFailuresAndEvenWithTheRightPassword()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var username = await AddUserAsync(factory);

        for (var i = 0; i < LoginSecurityStore.MaxFailures; i++)
        {
            using var wrong = await LoginAsync(client, username, "wrong-password");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        using var locked = await LoginAsync(client, username);
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.Contains("khóa tạm thời", await locked.Content.ReadAsStringAsync());
        Assert.NotNull(locked.Headers.RetryAfter);

        // Another account is not affected.
        using var other = await LoginAsync(client, await AddUserAsync(factory));
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task SuccessfulLoginResetsTheFailureCount()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var username = await AddUserAsync(factory);

        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < LoginSecurityStore.MaxFailures - 1; i++)
            {
                using var wrong = await LoginAsync(client, username, "wrong-password");
                Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            }

            using var ok = await LoginAsync(client, username);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }
    }

    [Fact]
    public void LockExpiresAfterFifteenMinutesAndTheCountStartsAgain()
    {
        var time = new FakeTime(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero));
        var store = new LoginSecurityStore(time);
        for (var i = 0; i < LoginSecurityStore.MaxFailures - 1; i++)
            Assert.False(store.RecordFailure("Admin", "10.0.0.1"));
        Assert.True(store.RecordFailure("admin", "10.0.0.1")); // Names are case-insensitive.

        Assert.True(store.TryGetLock("ADMIN", out var remaining));
        Assert.Equal(TimeSpan.FromMinutes(LoginSecurityStore.LockMinutes), remaining);

        time.Now = time.Now.AddMinutes(LoginSecurityStore.LockMinutes).AddSeconds(1);
        Assert.False(store.TryGetLock("admin", out _));
        Assert.False(store.RecordFailure("admin", "10.0.0.1"));
    }

    [Fact]
    public async Task LoginsEndpointCountsAttemptsAndNeverReturnsPasswords()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var admin = await AddUserAsync(factory);
        using var wrong = await LoginAsync(client, admin, "super-secret-wrong-password");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, admin));

        var raw = await client.GetStringAsync("/api/Monitoring/logins");
        Assert.DoesNotContain("super-secret-wrong-password", raw);
        Assert.DoesNotContain(Password, raw);
        var logins = JsonDocument.Parse(raw).RootElement;
        Assert.Equal(1, logins.GetProperty("failures24h").GetInt32());
        Assert.Equal(1, logins.GetProperty("successes24h").GetInt32());
        var recent = logins.GetProperty("recent");
        Assert.Equal("success", recent[0].GetProperty("result").GetString());
        Assert.Equal("failure", recent[1].GetProperty("result").GetString());
        Assert.Equal(admin, recent[0].GetProperty("username").GetString());
    }

    [Fact]
    public void PercentilesUseNearestRankAndTheMedianAveragesTheMiddlePair()
    {
        var samples = Enumerable.Range(1, 100).ToArray();
        Assert.Equal(95, RequestMetricsStore.Percentile(samples, 95));
        Assert.Equal(100, RequestMetricsStore.Percentile(samples, 100));
        Assert.Equal(51, RequestMetricsStore.Median(samples)); // (50 + 51) / 2 rounds up.
        Assert.Equal(7, RequestMetricsStore.Percentile([7], 95));
        Assert.Equal(0, RequestMetricsStore.Percentile([], 95));
        Assert.Equal(30, RequestMetricsStore.Median([50, 10, 30]));
    }

    [Fact]
    public void StoreKeepsSixtyMinutesAndReportsTotalsBucketsAndSlowestEndpoints()
    {
        var time = new FakeTime(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero));
        var store = new RequestMetricsStore(time);
        for (var i = 1; i <= 100; i++) store.Record("GET", "/api/Poi/{id}", i == 100 ? 500 : 200, i);
        store.Record("POST", "/api/Audio/generate", 200, 2400);

        time.Now = time.Now.AddMinutes(2);
        store.Record("GET", "/api/Tour", 200, 10);

        var snapshot = store.Snapshot();
        Assert.Equal(102, snapshot.Count);
        Assert.Equal(30, snapshot.Buckets.Count);
        Assert.Equal(1.0, snapshot.ServerErrorPercent); // 1 of 102, rounded to one decimal
        Assert.Equal(101, snapshot.Buckets[^2].Count);
        Assert.Equal(96, snapshot.Buckets[^2].P95Ms); // 101 samples: rank ceil(0.95 * 101) = 96
        Assert.Equal(1, snapshot.Buckets[^1].Count);
        Assert.Equal(10, snapshot.Buckets[^1].P95Ms);
        Assert.Equal(["POST /api/Audio/generate", "GET /api/Poi/{id}", "GET /api/Tour"],
            snapshot.Slowest.Select(e => $"{e.Method} {e.Route}"));
        Assert.Equal(50.5, snapshot.Slowest[1].AverageMs);

        // After an hour the old requests drop out.
        time.Now = time.Now.AddMinutes(61);
        Assert.Equal(0, store.Snapshot().Count);
    }

    [Fact]
    public async Task RequestsAreGroupedByRouteTemplateNotByRawPath()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        foreach (var id in new[] { 901, 902, 903 })
        {
            using var response = await client.GetAsync($"/api/Poi/{id}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        var admin = await AddUserAsync(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, admin));
        var performance = (await client.GetFromJsonAsync<JsonElement>("/api/Monitoring/performance"));
        var routes = performance.GetProperty("slowest").EnumerateArray()
            .Select(e => (Route: e.GetProperty("route").GetString(), Count: e.GetProperty("count").GetInt32()))
            .ToList();

        Assert.Contains(("/api/Poi/{id}", 3), routes);
        Assert.DoesNotContain(routes, r => r.Route!.Contains("901"));
        // The monitoring endpoints are not counted.
        Assert.DoesNotContain(routes, r => r.Route!.StartsWith("/api/Monitoring", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ErrorsEndpointGroupsRepeatsAndFiltersByLevel()
    {
        await using var factory = new ApiFactory();
        var errors = factory.Services.GetRequiredService<ErrorLogStore>();
        errors.Add(ErrorLogStore.WarningLevel, "Startup", "PublicBaseUrl trống");
        errors.Add(ErrorLogStore.ErrorLevel, "POST /api/Audio/generate", "Azure Speech trả HTTP 429");
        errors.Add(ErrorLogStore.ErrorLevel, "POST /api/Audio/generate", "Azure Speech trả HTTP 429");

        using var client = factory.CreateClient();
        var admin = await AddUserAsync(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, admin));

        var all = await client.GetFromJsonAsync<JsonElement[]>("/api/Monitoring/errors");
        Assert.Equal(2, all!.Length);
        var onlyErrors = await client.GetFromJsonAsync<JsonElement[]>("/api/Monitoring/errors?level=error");
        var group = Assert.Single(onlyErrors!);
        Assert.Equal(2, group.GetProperty("count").GetInt32());
        Assert.Equal("error", group.GetProperty("level").GetString());
        var warnings = await client.GetFromJsonAsync<JsonElement[]>("/api/Monitoring/errors?level=warning");
        Assert.Equal("Startup", Assert.Single(warnings!).GetProperty("source").GetString());
    }

    [Fact]
    public void LogProviderKeepsWarningsGroupsRepeatsAndRedactsSecrets()
    {
        var store = new ErrorLogStore(TimeProvider.System);
        using var provider = new ErrorLogProvider(store);
        var logger = provider.CreateLogger("WebAPI.Services.AzureSpeechProvider");

        Assert.False(logger.IsEnabled(LogLevel.Information));
        logger.LogInformation("Bỏ qua thông tin thường");
        logger.LogWarning("Azure Speech returned HTTP {StatusCode}.", 429);
        logger.LogWarning("Azure Speech returned HTTP {StatusCode}.", 429);
        logger.LogError(new InvalidOperationException("Key=abc123"),
            "Lỗi kết nối Data Source=C:\\secret\\FoodGuide.db; Key=abc123 Bearer eyJhbGciOi.payload.signature");

        var groups = store.Snapshot(null);
        Assert.Equal(2, groups.Count);
        var warning = Assert.Single(groups, g => g.Level == "warning");
        Assert.Equal(2, warning.Count);
        Assert.Equal("AzureSpeechProvider", warning.Source);
        var error = Assert.Single(groups, g => g.Level == "error");
        Assert.DoesNotContain("abc123", error.Message);
        Assert.DoesNotContain("secret", error.Message);
        Assert.DoesNotContain("eyJhbGciOi", error.Message);
        Assert.EndsWith("(InvalidOperationException)", error.Message);
    }

    [Fact]
    public async Task HealthReportsMissingAzureKeysAsNotConfiguredWithoutCallingTheNetwork()
    {
        await using var factory = new ApiFactory();
        var tiles = new OkHandler();
        using var offline = Offline(factory, tiles);
        using var client = offline.CreateClient();
        var admin = await AddUserAsync(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, admin));

        var report = await client.GetFromJsonAsync<JsonElement>("/api/Monitoring/health");
        var checks = report.GetProperty("checks").EnumerateArray()
            .ToDictionary(c => c.GetProperty("id").GetString()!, c => c);

        Assert.Equal(["api", "database", "speech", "translator", "public-link", "tiles"], checks.Keys);
        Assert.Equal("ok", checks["api"].GetProperty("state").GetString());
        Assert.Equal("ok", checks["database"].GetProperty("state").GetString());
        Assert.Equal("not_configured", checks["speech"].GetProperty("state").GetString());
        Assert.Equal("not_configured", checks["translator"].GetProperty("state").GetString());
        Assert.False(checks["translator"].GetProperty("affectsOverall").GetBoolean());
        Assert.Equal("warning", checks["public-link"].GetProperty("state").GetString());
        Assert.Equal("ok", checks["tiles"].GetProperty("state").GetString());
        Assert.Equal("warning", report.GetProperty("overall").GetString());
        Assert.Equal(1, tiles.Calls); // Only the tile probe reached the (stubbed) network.
    }

    [Fact]
    public async Task HealthIsCachedFor30SecondsAndAnUnreachableProbeIsOnlyAWarning()
    {
        await using var factory = new ApiFactory();
        using var offline = Offline(factory, new StubHandler(HttpStatusCode.ServiceUnavailable));
        using var client = offline.CreateClient();
        var admin = await AddUserAsync(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, admin));

        var first = await client.GetFromJsonAsync<JsonElement>("/api/Monitoring/health");
        var second = await client.GetFromJsonAsync<JsonElement>("/api/Monitoring/health");
        Assert.Equal(first.GetProperty("checkedAtUtc").GetDateTime(), second.GetProperty("checkedAtUtc").GetDateTime());
        var tiles = first.GetProperty("checks").EnumerateArray().Single(c => c.GetProperty("id").GetString() == "tiles");
        Assert.Equal("warning", tiles.GetProperty("state").GetString());
    }

    [Fact]
    public async Task ServerInfoReportsVersionEnvironmentAndMemory()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var admin = await AddUserAsync(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, admin));

        var info = await client.GetFromJsonAsync<JsonElement>("/api/Monitoring/server");
        Assert.Equal("Testing", info.GetProperty("environment").GetString());
        Assert.False(string.IsNullOrWhiteSpace(info.GetProperty("version").GetString()));
        Assert.True(info.GetProperty("workingSetBytes").GetInt64() > 0);
        Assert.True(info.GetProperty("uptimeSeconds").GetInt64() >= 0);
        Assert.Equal(JsonValueKind.Null, info.GetProperty("lastBackupUtc").ValueKind); // In-memory test database.
    }

    [Theory]
    [InlineData("/api/Monitoring/performance")]
    [InlineData("/api/Monitoring/health")]
    [InlineData("/api/Monitoring/logins")]
    [InlineData("/api/Monitoring/errors")]
    [InlineData("/api/Monitoring/server")]
    public async Task NewMonitoringEndpointsAreAdminOnly(string path)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var anonymous = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var staff = await AddUserAsync(factory, "Staff", poiId: 1);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(client, staff));
        using var forbidden = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }
}
