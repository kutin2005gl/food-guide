using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WebAPI.Data;
using WebAPI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<TranslateService>();
builder.Services.AddSingleton<IMultiUserAudioQueueService, MultiUserAudioQueueService>();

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

// Tự động migrate và seed data khi khởi động
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SupportedLanguageSeeder.Seed(db);
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseStaticFiles();
app.UseCors();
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
