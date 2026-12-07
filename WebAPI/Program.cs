using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using WebAPI.Authentication;
using WebAPI.Controllers;
using WebAPI.Data;
using WebAPI.Monitoring;
using WebAPI.Services;
using WebAPI.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.OperationFilter<BearerOperationFilter>();
});
builder.Services.AddDashboardAuthentication();
builder.Services.AddRateLimiter(options => RequestLimits.Configure(options, builder.Configuration));
builder.Services.AddHttpClient();
builder.Services.AddSingleton<TranslateService>();
builder.Services.AddScoped<TourTranslationService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TourBackfillThrottle>();
builder.Services.AddHttpClient(AzureSpeechProvider.ClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RedactLoggedHeaders(_ => true);
builder.Services.AddSingleton<ITtsProvider>(services => new AzureSpeechProvider(
    services.GetRequiredService<IHttpClientFactory>(),
    services.GetRequiredService<IConfiguration>()["AzureTts:Region"]?.Trim(),
    services.GetRequiredService<IConfiguration>()["AzureTts:Key"],
    services.GetRequiredService<ILogger<AzureSpeechProvider>>()));
builder.Services.AddSingleton<IAudioCacheService, AudioCacheService>();

// Technical monitoring: everything lives in memory and resets when the API restarts.
builder.Services.AddSingleton<RequestMetricsStore>();
builder.Services.AddSingleton<ErrorLogStore>();
builder.Services.AddSingleton<LoginSecurityStore>();
builder.Services.AddSingleton<HealthChecker>();
builder.Services.AddSingleton<ServerInfoProvider>();
builder.Services.AddHttpClient(HealthChecker.ProbeClientName).RedactLoggedHeaders(_ => true);
builder.Services.AddSingleton<ILoggerProvider>(services => new ErrorLogProvider(services.GetRequiredService<ErrorLogStore>()));

// Dùng SQLite cho dev
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddCors(options =>
{
    var section = builder.Configuration.GetSection("Cors:AllowedOrigins");
    if (!string.IsNullOrEmpty(section.Value))
    {
        throw new InvalidOperationException("Cors:AllowedOrigins must be an array of absolute HTTP or HTTPS origins.");
    }

    var allowedOrigins = section.GetChildren().Select(ReadCorsOrigin).ToArray();
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Validate the allowlist before starting database migrations.
_ = app.Services.GetRequiredService<IOptions<CorsOptions>>().Value;
if (app.Services.GetRequiredService<JwtTokens>().UsesTemporaryKey)
{
    app.Logger.LogWarning("Jwt:Key is missing. Using a temporary Development key. Tokens become invalid when the API restarts.");
}

// Tự động migrate và seed data khi khởi động
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var isNewDatabase = !db.Database.GetAppliedMigrations().Any();
    db.Database.Migrate();
    if (isNewDatabase)
        VinhKhanhSeeder.SeedNewDatabase(db);
    SupportedLanguageSeeder.Seed(db);
    await SeedAdmin.ApplyAsync(db, app.Configuration, app.Logger);
}

app.UseMiddleware<RequestMetricsMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.Use(async (context, next) =>
{
    int? staticPoiId = null;
    if (context.Request.Path.StartsWithSegments("/images/pois", out var imagePath))
    {
        if (!PoiController.IsServableImageExtension(Path.GetExtension(imagePath.Value)))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var imageName = Path.GetFileNameWithoutExtension(imagePath.Value);
        if (imageName is not null && imageName.StartsWith("poi_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(imageName.AsSpan(4), out var imagePoiId))
            staticPoiId = imagePoiId;

        context.Response.Headers.XContentTypeOptions = "nosniff";
    }
    else if (context.Request.Path.StartsWithSegments("/audio", out var audioPath))
    {
        var parts = Path.GetFileNameWithoutExtension(audioPath.Value)?.Split('_', 3);
        if (parts is [var prefix, var id, _] && prefix.Equals("tts", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(id, out var audioPoiId))
            staticPoiId = audioPoiId;
    }

    if (staticPoiId is int poiId && await context.RequestServices.GetRequiredService<AppDbContext>()
            .IsUnverifiedPoiAsync(poiId, context.RequestAborted))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next(context);
});
app.UseStaticFiles();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    // Anonymous callers can omit credentials. If a caller supplies a bearer token, validate it.
    if (context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null &&
        context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
        context.User.Identity?.IsAuthenticated != true)
    {
        await context.ChallengeAsync();
        return;
    }

    await next(context);
});
app.UseAuthorization();
app.MapControllers();
app.Run();

static string ReadCorsOrigin(IConfigurationSection entry)
{
    var origin = entry.Value;
    if (!uint.TryParse(entry.Key, out _) ||
        origin is null ||
        !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
        uri.Scheme is not ("http" or "https") ||
        !uri.IsWellFormedOriginalString() ||
        !origin.StartsWith($"{uri.Scheme}://", StringComparison.OrdinalIgnoreCase) ||
        origin.AsSpan(uri.Scheme.Length + 3).IndexOfAny("/?#@*") >= 0 ||
        origin.EndsWith(':'))
    {
        throw new InvalidOperationException(
            $"{entry.Path} must be an absolute HTTP or HTTPS origin in the form scheme://host[:port].");
    }

    return uri.GetComponents(UriComponents.SchemeAndServer, UriFormat.UriEscaped);
}
