using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebAPI.Data;
using WebAPI.Models.Entities;
using Xunit;

namespace WebAPI.Tests;

public sealed class AuthorizationTests : IAsyncLifetime
{
    private const string Password = "integration-test-password";
    private readonly ApiFactory factory = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => factory.DisposeAsync().AsTask();

    [Fact]
    public async Task PublicEndpointsWorkWithoutCredentials()
    {
        var admin = await AddAccountAsync("Admin");
        using var client = factory.CreateClient();
        foreach (var path in new[]
        {
            "/api/Poi", "/api/Poi/1", "/api/Tour", "/api/Language", "/api/Translation/1",
            "/api/Qr/settings", "/api/Qr/1", "/api/Qr/1/deep-link", "/api/Qr/1/metadata",
            "/p/1", "/swagger/index.html"
        })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var analytics = await client.PostAsJsonAsync("/api/Analytics/event", new { eventType = "poi_listen", poiId = 1 });
        using var usage = await client.PostAsJsonAsync("/api/Usage/events", new { eventType = "app_open" });
        Assert.Equal(HttpStatusCode.OK, analytics.StatusCode);
        Assert.Equal(HttpStatusCode.OK, usage.StatusCode);

        var login = await LoginAsync(client, admin.Username);
        Assert.Equal(admin.Username, login.Username);
        Assert.Equal(admin.FullName, login.FullName);
        Assert.Equal(admin.Role, login.Role);
        Assert.Equal(admin.PoiId, login.PoiId);
        Assert.Equal("Đăng nhập thành công", login.Message);
        Assert.InRange(login.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(479), DateTimeOffset.UtcNow.AddMinutes(480));
    }

    [Fact]
    public void OnlyAllowlistedControllerEndpointsAreAnonymous()
    {
        string[] expected =
        [
            "GET api/audio/{poiid:int}/{language}", "GET api/language", "GET api/poi", "GET api/poi/{id}", "GET api/qr/settings",
            "GET api/qr/{poiid:int}", "GET api/qr/{poiid:int}/deep-link", "GET api/qr/{poiid:int}/metadata",
            "GET api/tour", "GET api/translation/{poiid}", "GET p/{poiid:int}",
            "POST api/analytics/event", "POST api/auth/login", "POST api/usage/events"
        ];

        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .ToArray();

        var anonymous = routes.Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods
                .Select(method => $"{method} {endpoint.RoutePattern.RawText!.TrimStart('/').ToLowerInvariant()}"));
        Assert.Equal(expected.Order(), anonymous.Order());

        Assert.All(routes.Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null), endpoint =>
            Assert.Contains(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(), policy => !string.IsNullOrEmpty(policy.Roles)));
    }

    [Fact]
    public async Task SwaggerAdvertisesBearerAuthenticationForProtectedOperations()
    {
        using var client = factory.CreateClient();
        using var swagger = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        var root = swagger.RootElement;
        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var paths = root.GetProperty("paths");
        var protectedOperation = paths.GetProperty("/api/Auth/register").GetProperty("post");
        Assert.True(protectedOperation.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        var publicOperation = paths.GetProperty("/api/Auth/login").GetProperty("post");
        Assert.False(publicOperation.TryGetProperty("security", out _));
    }

    [Fact]
    public async Task AdminEndpointsRejectAnonymousAndStaff()
    {
        using var client = factory.CreateClient();
        var staff = await AddAccountAsync("Staff", poiId: 1);
        var token = (await LoginAsync(client, staff.Username)).Token;
        (HttpMethod Method, string Path)[] adminEndpoints =
        [
            (HttpMethod.Post, "/api/Auth/register"), (HttpMethod.Get, "/api/Auth/users"),
            (HttpMethod.Put, "/api/Auth/users/1"),
            (HttpMethod.Put, "/api/Auth/users/1/toggle"),
            (HttpMethod.Post, "/api/Poi"), (HttpMethod.Delete, "/api/Poi/1"),
            (HttpMethod.Post, "/api/Tour"), (HttpMethod.Put, "/api/Tour/1"), (HttpMethod.Delete, "/api/Tour/1"),
            (HttpMethod.Post, "/api/Language"), (HttpMethod.Delete, "/api/Language/1"),
            (HttpMethod.Get, "/api/Analytics/summary"), (HttpMethod.Get, "/api/Analytics/active-users"),
            (HttpMethod.Get, "/api/Analytics/top-pois"), (HttpMethod.Get, "/api/Analytics/avg-duration"),
            (HttpMethod.Get, "/api/Analytics/heatmap"), (HttpMethod.Get, "/api/Analytics/routes"),
            (HttpMethod.Get, "/api/Analytics/trend"), (HttpMethod.Get, "/api/Analytics/events"),
            (HttpMethod.Get, "/api/Monitoring/summary"), (HttpMethod.Get, "/api/Monitoring/weekly"),
            (HttpMethod.Get, "/api/Monitoring/performance"), (HttpMethod.Get, "/api/Monitoring/health"),
            (HttpMethod.Get, "/api/Monitoring/logins"), (HttpMethod.Get, "/api/Monitoring/errors"),
            (HttpMethod.Get, "/api/Monitoring/server"),
            (HttpMethod.Get, "/api/Usage/summary"), (HttpMethod.Get, "/api/Translation/stats"),
            (HttpMethod.Get, "/api/AudioQueue/status")
        ];

        foreach (var (method, path) in adminEndpoints)
        {
            await AssertStatusAsync(HttpStatusCode.Unauthorized, client, method, path);
            await AssertStatusAsync(HttpStatusCode.Forbidden, client, method, path, token);
        }

        var admin = await AddAccountAsync("Admin");
        var adminToken = (await LoginAsync(client, admin.Username)).Token;
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Get, "/api/Auth/users", adminToken);
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Get, "/api/AudioQueue/status", adminToken);
    }

    [Fact]
    public async Task StaffCanWriteOnlyToAssignedPoi()
    {
        using var handler = new SpeechTestHandler((call, _, _) => Task.FromResult(call == 1
            ? SpeechTestHandler.AudioResponse()
            : new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        await using var speechHost = factory.WithSpeechProvider(handler);
        using var client = speechHost.CreateClient();
        var staff = await AddAccountAsync("Staff", poiId: 1);
        var token = (await LoginAsync(client, staff.Username)).Token;
        var poi = new { name = "Test POI", description = "Test description", latitude = 10.7, longitude = 106.7, radiusMeters = 30 };
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client, HttpMethod.Put, "/api/Poi/1", body: poi);
        await AssertStatusAsync(HttpStatusCode.Forbidden, client, HttpMethod.Put, "/api/Poi/2", token, poi);
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Put, "/api/Poi/1", token, poi);

        await AssertStatusAsync(HttpStatusCode.Unauthorized, client, HttpMethod.Delete, "/api/Translation/2");
        // Translation ID 3 belongs to POI 2. Translation ID 2 belongs to POI 1.
        await AssertStatusAsync(HttpStatusCode.Forbidden, client, HttpMethod.Delete, "/api/Translation/3", token);
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Delete, "/api/Translation/2", token);

        var text = new { poiId = 1, language = "vi", text = "Test text" };
        var otherText = new { poiId = 2, text.language, text.text };
        foreach (var route in new[] { "/api/Translation", "/api/Tts/generate", "/api/AudioQueue/enqueue" })
        {
            await AssertStatusAsync(HttpStatusCode.Unauthorized, client, HttpMethod.Post, route, body: text);
            await AssertStatusAsync(HttpStatusCode.Forbidden, client, HttpMethod.Post, route, token, otherText);
        }

        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Post, "/api/Tts/generate", token, text);
        // Enqueue the stored narration so the public audio endpoint can reuse its cache entry.
        await using var database = factory.OpenDatabaseContext();
        var storedText = await database.Translations
            .Where(t => t.PoiId == text.poiId && t.Language == text.language)
            .Select(t => t.Text)
            .SingleAsync();
        using var enqueueRequest = new HttpRequestMessage(HttpMethod.Post, "/api/AudioQueue/enqueue")
        {
            Content = JsonContent.Create(new { text.poiId, text.language, text = storedText })
        };
        enqueueRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var enqueue = await client.SendAsync(enqueueRequest);
        Assert.Equal(HttpStatusCode.OK, enqueue.StatusCode);
        using var result = JsonDocument.Parse(await enqueue.Content.ReadAsStringAsync());
        Assert.Matches("^[0-9a-f]{64}$", result.RootElement.GetProperty("audioKey").GetString()!);
        Assert.Equal(0, result.RootElement.GetProperty("pending").GetInt32());

        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        Assert.Equal(1, handler.Calls);
        await AssertStatusAsync(HttpStatusCode.ServiceUnavailable, client, HttpMethod.Post, "/api/AudioQueue/enqueue",
            token, new { text.poiId, text.language, text = "Nội dung khác." });
        Assert.Equal(2, handler.Calls);

        // With an empty image, an authorized call reaches the controller's validation without writing a file.
        await AssertUploadStatusAsync(HttpStatusCode.Unauthorized, client, 1, null);
        await AssertUploadStatusAsync(HttpStatusCode.Forbidden, client, 2, token);
        await AssertUploadStatusAsync(HttpStatusCode.BadRequest, client, 1, token);
    }

    [Fact]
    public async Task ExistingTokenUsesCurrentAccountState()
    {
        using var client = factory.CreateClient();
        var admin = await AddAccountAsync("Admin");
        var user = await AddAccountAsync("Admin");
        var adminToken = (await LoginAsync(client, admin.Username)).Token;
        var token = (await LoginAsync(client, user.Username)).Token;
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Get, "/api/Auth/users", token);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AdminUsers.Attach(user);
        user.Role = "Staff";
        user.PoiId = 2;
        await db.SaveChangesAsync();

        await AssertStatusAsync(HttpStatusCode.Forbidden, client, HttpMethod.Get, "/api/Auth/users", token);
        var text = new { poiId = 2, language = "vi", text = "Reassigned POI" };
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Post, "/api/Tts/generate", token, text);
        user.PoiId = 1;
        await db.SaveChangesAsync();
        await AssertStatusAsync(HttpStatusCode.Forbidden, client, HttpMethod.Post, "/api/Tts/generate", token, text);

        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Put, $"/api/Auth/users/{user.Id}/toggle", adminToken);
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client, HttpMethod.Get, "/api/Auth/users", token);
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client, HttpMethod.Get, "/api/Poi", token);
        db.AdminUsers.Remove(user);
        await db.SaveChangesAsync();
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client, HttpMethod.Get, "/api/Auth/users", token);
    }

    [Fact]
    public async Task RegisterValidatesRolePasswordAndAssignmentAndStoresUtcTime()
    {
        using var client = factory.CreateClient();
        var admin = await AddAccountAsync("Admin");
        var token = (await LoginAsync(client, admin.Username)).Token;

        foreach (var input in new[]
        {
            (Role: "admin", Password, PoiId: (int?)null),
            (Role: "Admin,Staff", Password, PoiId: (int?)null),
            (Role: "Staff", Password: "short", PoiId: (int?)1)
        })
        {
            var body = new { username = "invalid", input.Password, fullName = "Invalid", input.Role, input.PoiId };
            await AssertStatusAsync(HttpStatusCode.BadRequest, client, HttpMethod.Post, "/api/Auth/register", token, body);
        }

        var before = DateTime.UtcNow;
        var username = $"registered-{Guid.NewGuid():N}";
        var valid = new { username, password = Password, fullName = "Nhân viên", role = "Staff", poiId = 1 };
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Post, "/api/Auth/register", token, valid);
        await AssertStatusAsync(HttpStatusCode.BadRequest, client, HttpMethod.Post, "/api/Auth/register", token, valid);
        await AssertStatusAsync(HttpStatusCode.BadRequest, client, HttpMethod.Put, $"/api/Auth/users/{admin.Id}/toggle", token);
        await AssertStatusAsync(HttpStatusCode.OK, client, HttpMethod.Get, "/api/Auth/users", token);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var staff = await db.AdminUsers.SingleAsync(u => u.Username == username);
        Assert.Equal(1, staff.PoiId);
        Assert.InRange(staff.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal("Staff", (await LoginAsync(client, username)).Role);
    }

    [Fact]
    public async Task StaffRegistrationAndRoleChangesRequireAnActivePoi()
    {
        using var client = factory.CreateClient();
        var admin = await AddAccountAsync("Admin");
        var target = await AddAccountAsync("Admin");
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await LoginAsync(client, admin.Username)).Token);
        var updatePath = $"/api/Auth/users/{target.Id}";

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var inactive = await db.Pois.SingleAsync(p => p.Id == 2);
            inactive.IsActive = false;
            await db.SaveChangesAsync();
        }

        var registration = new { username = "new-staff", password = Password, fullName = "Nhân viên", role = "Staff" };
        using (var missingAssignment = await client.PostAsJsonAsync("/api/Auth/register", registration))
        {
            await AssertAssignmentErrorAsync(missingAssignment);
        }

        foreach (int? poiId in new int?[] { null, 9999, 2 })
        {
            using var register = await client.PostAsJsonAsync("/api/Auth/register", new
            {
                registration.username, registration.password, registration.fullName, registration.role, poiId
            });
            await AssertAssignmentErrorAsync(register);
            using var update = await client.PutAsJsonAsync(updatePath, new { role = "Staff", poiId });
            await AssertAssignmentErrorAsync(update);
        }

        var unchanged = await LoginAsync(client, target.Username);
        Assert.Equal("Admin", unchanged.Role);
        Assert.Null(unchanged.PoiId);

        using var assign = await client.PutAsJsonAsync(updatePath, new { role = "Staff", poiId = 1 });
        Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        using var detach = await client.PutAsJsonAsync(updatePath, new { role = "Staff", poiId = (int?)null });
        await AssertAssignmentErrorAsync(detach);

        var assigned = await LoginAsync(client, target.Username);
        Assert.Equal("Staff", assigned.Role);
        Assert.Equal(1, assigned.PoiId);

        using var selfDemotion = await client.PutAsJsonAsync($"/api/Auth/users/{admin.Id}", new { role = "Staff", poiId = 1 });
        Assert.Equal(HttpStatusCode.BadRequest, selfDemotion.StatusCode);
        Assert.Equal("Admin", (await LoginAsync(client, admin.Username)).Role);
    }

    private static async Task AssertAssignmentErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<LoginError>();
        Assert.Equal("Tài khoản Staff phải được gán một địa điểm đang hoạt động.", error?.Message);
    }

    [Fact]
    public async Task LoginDoesNotDistinguishUnknownWrongPasswordOrMalformedHash()
    {
        using var client = factory.CreateClient();
        var user = await AddAccountAsync("Staff");
        var expected = await GetLoginFailureAsync(user.Username, "wrong password");
        Assert.Equal("Tên đăng nhập hoặc mật khẩu không đúng.", expected);
        Assert.Equal(expected, await GetLoginFailureAsync("unknown-user", Password));

        foreach (var hash in new[] { "", "malformed hash", "$2a$11$short", "$2a$zz$invalid-work-factor" })
        {
            var malformed = await AddAccountAsync("Staff", hash: hash);
            Assert.Equal(expected, await GetLoginFailureAsync(malformed.Username, Password));
        }

        async Task<string?> GetLoginFailureAsync(string username, string password)
        {
            using var response = await client.PostAsJsonAsync("/api/Auth/login", new { username, password });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<LoginError>())?.Message;
        }
    }

    private async Task<AdminUser> AddAccountAsync(string role, int? poiId = null, string? hash = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new AdminUser
        {
            Username = $"{role}-{Guid.NewGuid():N}", FullName = "Tài khoản kiểm thử", Role = role, PoiId = poiId,
            PasswordHash = hash ?? BCrypt.Net.BCrypt.HashPassword(Password, 4), CreatedAt = DateTime.UtcNow
        };
        db.AdminUsers.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<LoginResponse> LoginAsync(HttpClient client, string username)
    {
        using var response = await client.PostAsJsonAsync("/api/Auth/login", new { username, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        return login;
    }

    private static async Task AssertStatusAsync(HttpStatusCode expected, HttpClient client, HttpMethod method,
        string path, string? token = null, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected, $"{method} {path}: expected {expected} but got {response.StatusCode}.");
    }

    private static async Task AssertUploadStatusAsync(HttpStatusCode expected, HttpClient client, int poiId, string? token)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([]), "file", "test.jpg");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/Poi/{poiId}/upload-image") { Content = content };
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, response.StatusCode);
    }

    private sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, string Username, string FullName,
        string Role, int? PoiId, string Message);
    private sealed record LoginError(string Message);
}
