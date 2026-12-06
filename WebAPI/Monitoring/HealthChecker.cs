using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Services;

namespace WebAPI.Monitoring;

public static class HealthState
{
    public const string Ok = "ok";
    public const string Warning = "warning";
    public const string Error = "error";
    public const string NotConfigured = "not_configured";
}

public sealed record HealthCheckDto(string Id, string Name, string State, string Metric, string Note, long? Ms,
    bool AffectsOverall = true);

public sealed record HealthReportDto(string Overall, DateTime CheckedAtUtc, List<HealthCheckDto> Checks);

// Runs the service checks in parallel (3 s each) and keeps the result for 30 s.
// The probes only call free "list" endpoints: they never spend synthesis or translation characters.
public sealed partial class HealthChecker(
    IHttpClientFactory clients,
    IConfiguration configuration,
    IServiceScopeFactory scopes,
    TimeProvider time)
{
    public const string ProbeClientName = "MonitoringProbe";
    public const string DefaultTileUrl = "https://tile.openstreetmap.de/0/0/0.png";
    private const string DefaultTranslatorEndpoint = "https://api.cognitive.microsofttranslator.com";
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MinForcedInterval = TimeSpan.FromSeconds(2);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private HealthReportDto? _cached;

    public async Task<HealthReportDto> GetAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var now = time.GetUtcNow().UtcDateTime;
            if (_cached is { } cached)
            {
                var age = now - cached.CheckedAtUtc;
                if (age < (forceRefresh ? MinForcedInterval : CacheDuration)) return cached;
            }

            var checks = await Task.WhenAll(
                CheckApi(), CheckDatabaseAsync(cancellationToken), CheckSpeechAsync(cancellationToken),
                CheckTranslatorAsync(cancellationToken), CheckPublicLink(), CheckTilesAsync(cancellationToken));
            var counted = checks.Where(c => c.AffectsOverall).ToList();
            var overall = counted.Any(c => c.State == HealthState.Error) ? HealthState.Error
                : counted.Any(c => c.State is HealthState.Warning or HealthState.NotConfigured) ? HealthState.Warning
                : HealthState.Ok;
            return _cached = new HealthReportDto(overall, time.GetUtcNow().UtcDateTime, checks.ToList());
        }
        finally
        {
            _gate.Release();
        }
    }

    private Task<HealthCheckDto> CheckApi()
    {
        var uptime = ServerInfoProvider.Uptime(time);
        return Task.FromResult(new HealthCheckDto("api", "Web API", HealthState.Ok,
            $"Chạy được {ServerInfoProvider.FormatDuration(uptime)}", "API đang nhận request", null));
    }

    private async Task<HealthCheckDto> CheckDatabaseAsync(CancellationToken cancellationToken)
    {
        const string name = "Cơ sở dữ liệu";
        using var timeout = Timeout(cancellationToken);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("SELECT 1", timeout.Token);
            var ms = stopwatch.ElapsedMilliseconds;
            var migration = (await db.Database.GetAppliedMigrationsAsync(timeout.Token)).LastOrDefault();
            var size = ServerInfoProvider.DatabaseFile(db.Database.GetConnectionString()) is { Exists: true } file
                ? $" · {ServerInfoProvider.FormatBytes(file.Length)}" : string.Empty;
            return new HealthCheckDto("database", name, HealthState.Ok, $"SQLite · {ms} ms{size}",
                migration is null ? "Chưa có migration" : $"Migration mới nhất: {MigrationName().Replace(migration, "")}", ms);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckDto("database", name, HealthState.Error,
                ex is OperationCanceledException ? "Quá 3 giây" : "Không truy vấn được", "Kiểm tra file database và quyền ghi", null);
        }
    }

    private async Task<HealthCheckDto> CheckSpeechAsync(CancellationToken cancellationToken)
    {
        const string name = "Azure Speech";
        const string purpose = "Đọc thuyết minh và tạo MP3";
        var region = configuration["AzureTts:Region"]?.Trim();
        var key = configuration["AzureTts:Key"];
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrEmpty(region) || !region.All(char.IsAsciiLetterOrDigit))
            return new HealthCheckDto("speech", name, HealthState.NotConfigured, "Chưa có AzureTts:Key",
                "Chưa tạo được audio mới: cấu hình AzureTts__Key", null);

        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://{region}.tts.speech.microsoft.com/cognitiveservices/voices/list");
        request.Headers.Add("Ocp-Apim-Subscription-Key", key);
        var probe = await ProbeAsync(AzureSpeechProvider.ClientName, request, cancellationToken);
        return probe.Ok
            ? new HealthCheckDto("speech", name, HealthState.Ok, $"Gọi thử {probe.Ms} ms", purpose, probe.Ms)
            : new HealthCheckDto("speech", name, HealthState.Error, probe.Detail, "Kiểm tra khóa và region Azure Speech", probe.Ms);
    }

    private async Task<HealthCheckDto> CheckTranslatorAsync(CancellationToken cancellationToken)
    {
        const string name = "Azure Translator";
        var key = configuration["AzureTranslator:Key"];
        if (string.IsNullOrWhiteSpace(key))
            // The app translates with the free GTranslate library, so this is optional.
            return new HealthCheckDto("translator", name, HealthState.NotConfigured, "Chưa có AzureTranslator:Key",
                "Đang dùng bộ dịch miễn phí GTranslate", null, AffectsOverall: false);

        var endpoint = configuration["AzureTranslator:Endpoint"]?.Trim().TrimEnd('/') is { Length: > 0 } custom
            ? custom : DefaultTranslatorEndpoint;
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{endpoint}/languages?api-version=3.0&scope=translation");
        request.Headers.Add("Ocp-Apim-Subscription-Key", key);
        if (configuration["AzureTranslator:Region"] is { Length: > 0 } region)
            request.Headers.Add("Ocp-Apim-Subscription-Region", region);
        var probe = await ProbeAsync(ProbeClientName, request, cancellationToken);
        return probe.Ok
            ? new HealthCheckDto("translator", name, HealthState.Ok, $"Gọi thử {probe.Ms} ms",
                "Dịch nội dung thuyết minh (kiểm tra kết nối, không tốn ký tự)", probe.Ms)
            : new HealthCheckDto("translator", name, HealthState.Warning, probe.Detail, "Kiểm tra kết nối Azure Translator", probe.Ms);
    }

    private Task<HealthCheckDto> CheckPublicLink()
    {
        const string name = "Link công khai (QR)";
        var url = configuration["PublicBaseUrl"]?.Trim();
        var result = string.IsNullOrEmpty(url)
            ? new HealthCheckDto("public-link", name, HealthState.Warning, "PublicBaseUrl trống",
                "Khách ngoài mạng nhà chưa quét được QR. Bật ngrok hoặc đặt PublicBaseUrl", null)
            : Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
                ? new HealthCheckDto("public-link", name, HealthState.Ok, uri.GetLeftPart(UriPartial.Authority),
                    "Mã QR dùng địa chỉ này", null)
                : new HealthCheckDto("public-link", name, HealthState.Warning, "PublicBaseUrl không hợp lệ",
                    "Cần một địa chỉ đầy đủ, ví dụ https://ten-mien.example", null);
        return Task.FromResult(result);
    }

    private async Task<HealthCheckDto> CheckTilesAsync(CancellationToken cancellationToken)
    {
        const string name = "Bản đồ (OSM tiles)";
        var url = configuration["Monitoring:TileUrl"] is { Length: > 0 } custom ? custom : DefaultTileUrl;
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var probe = await ProbeAsync(ProbeClientName, request, cancellationToken);
        return probe.Ok
            ? new HealthCheckDto("tiles", name, HealthState.Ok, $"Tải ô bản đồ {probe.Ms} ms", "Kiểm tra từ máy chủ", probe.Ms)
            : new HealthCheckDto("tiles", name, HealthState.Warning, probe.Detail, "Trang quản trị có thể không hiện nền bản đồ", probe.Ms);
    }

    private async Task<(bool Ok, long Ms, string Detail)> ProbeAsync(
        string clientName, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var timeout = Timeout(cancellationToken);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var client = clients.CreateClient(clientName);
            request.Headers.UserAgent.ParseAdd("FoodGuide-Monitoring");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var ok = response.IsSuccessStatusCode;
            return (ok, stopwatch.ElapsedMilliseconds, ok ? "ok" : $"HTTP {(int)response.StatusCode}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (false, stopwatch.ElapsedMilliseconds, "Quá 3 giây");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidOperationException)
        {
            return (false, stopwatch.ElapsedMilliseconds, "Không kết nối được");
        }
    }

    private static CancellationTokenSource Timeout(CancellationToken cancellationToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(CheckTimeout);
        return source;
    }

    [GeneratedRegex(@"^\d{14}_")]
    private static partial Regex MigrationName();
}
