using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebAPI.Services.Interfaces;
using Xunit;

namespace WebAPI.Tests;

public sealed class AudioTests
{
    [Fact]
    public async Task PublicAudioUsesStoredTextEscapesSsmlAndCachesTheMp3()
    {
        const string storedText = "Phở & \"bún\" <break time='3s'/> > cháo";
        using var handler = new SpeechTestHandler(async (_, request, token) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://eastasia.tts.speech.microsoft.com/cognitiveservices/v1", request.RequestUri!.AbsoluteUri);
            Assert.Equal("mock-speech-key", Assert.Single(request.Headers.GetValues("Ocp-Apim-Subscription-Key")));
            Assert.Equal("audio-24khz-48kbitrate-mono-mp3", Assert.Single(request.Headers.GetValues("X-Microsoft-OutputFormat")));
            Assert.Equal("application/ssml+xml", request.Content!.Headers.ContentType!.MediaType);
            var markup = await request.Content.ReadAsStringAsync(token);
            Assert.Contains("&amp;", markup);
            Assert.Contains("&lt;break", markup);
            var speak = XElement.Parse(markup);
            XNamespace ssml = "http://www.w3.org/2001/10/synthesis";
            Assert.Equal(ssml + "speak", speak.Name);
            Assert.Equal("vi-VN", (string?)speak.Attribute(XNamespace.Xml + "lang"));
            var voice = Assert.Single(speak.Elements(ssml + "voice"));
            Assert.Equal("vi-VN-HoaiMyNeural", (string?)voice.Attribute("name"));
            Assert.Empty(voice.Elements());
            Assert.Equal(storedText, voice.Value);
            return SpeechTestHandler.AudioResponse();
        });

        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();
        await SetVietnameseTextAsync(factory, storedText);

        using var result = await client.GetAsync("/api/audio/1/VI?text=caller-supplied");
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal("audio/mpeg", result.Content.Headers.ContentType!.MediaType);
        Assert.Equal(SpeechTestHandler.Mp3, await result.Content.ReadAsByteArrayAsync());

        using var range = new HttpRequestMessage(HttpMethod.Get, "/api/audio/1/vi");
        range.Headers.Range = new RangeHeaderValue(0, 1);
        using var cached = await client.SendAsync(range);
        Assert.Equal(HttpStatusCode.PartialContent, cached.StatusCode);
        Assert.Equal(SpeechTestHandler.Mp3[..2], await cached.Content.ReadAsByteArrayAsync());
        Assert.Equal(1, handler.Calls);

        var file = Assert.Single(Directory.GetFiles(factory.AudioCacheDirectory));
        Assert.Equal(SpeechTestHandler.Mp3, await File.ReadAllBytesAsync(file));
        using var direct = await client.GetAsync($"/audio/tts-cache/{Path.GetFileName(file)}");
        Assert.Equal(HttpStatusCode.Unauthorized, direct.StatusCode);
    }

    [Fact]
    public async Task TextAndVoiceChangesProduceSeparateFiles()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();

        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        var original = Assert.Single(Directory.GetFiles(factory.AudioCacheDirectory));

        await SetVietnameseTextAsync(factory, "Nội dung mới.");
        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        Assert.Single(Directory.GetFiles(factory.AudioCacheDirectory), file => file != original);

        host.Services.GetRequiredService<IConfiguration>()["AzureTts:Voices:vi"] = "vi-VN-NamMinhNeural";
        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        Assert.Equal(3, handler.Calls);
        Assert.Equal(3, Directory.GetFiles(factory.AudioCacheDirectory, "*.mp3").Length);
    }

    [Fact]
    public async Task ConcurrentRequestsShareGenerationAndCancelIndependently()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new SpeechTestHandler(async (call, _, token) =>
        {
            if (call == 1)
            {
                started.SetResult();
                await release.Task.WaitAsync(token);
            }

            return SpeechTestHandler.AudioResponse();
        });
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        var cache = host.Services.GetRequiredService<IAudioCacheService>();
        using var cancellation = new CancellationTokenSource();

        var first = cache.GetOrCreateAsync("Cùng nội dung.", "vi", cancellation.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var second = cache.GetOrCreateAsync("Cùng nội dung.", "vi", CancellationToken.None);
        var third = cache.GetOrCreateAsync("Cùng nội dung.", "vi", CancellationToken.None);
        var different = cache.GetOrCreateAsync("Nội dung khác.", "vi", CancellationToken.None);
        Assert.Equal(2, cache.PendingCount);
        Assert.Equal(1, handler.Calls);

        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        release.SetResult();

        var results = await Task.WhenAll(second, third, different).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.All(results, result => Assert.NotNull(result));
        Assert.Equal(results[0], results[1]);
        Assert.NotEqual(results[0], results[2]);
        Assert.Equal(2, handler.Calls);
        Assert.Equal(0, cache.PendingCount);
    }

    [Fact]
    public async Task CacheHitsStayAvailableWhenProviderBudgetIsUsed()
    {
        await using var factory = new ApiFactory(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["AzureTts:MaxRequestsPerHour"] = "1" }));
        using var handler = new SpeechTestHandler();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();

        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        using var secondNarration = await client.GetAsync("/api/audio/2/vi");
        await AssertUnavailableAsync(secondNarration);
        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task MissingKeyReturnsUnavailableWithoutSendingARequest()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler, subscriptionKey: null);
        using var client = host.CreateClient();

        using var result = await client.GetAsync("/api/audio/1/vi");
        await AssertUnavailableAsync(result);
        Assert.Equal(0, handler.Calls);
        Assert.False(Directory.Exists(factory.AudioCacheDirectory));
    }

    [Fact]
    public async Task ProviderFailureReturnsUnavailableAndCanBeRetried()
    {
        using var handler = new SpeechTestHandler((call, _, _) => Task.FromResult(call == 1
            ? new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("provider details") }
            : SpeechTestHandler.AudioResponse()));
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();

        using var result = await client.GetAsync("/api/audio/1/vi");
        await AssertUnavailableAsync(result);
        Assert.False(Directory.Exists(factory.AudioCacheDirectory));

        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/1/vi"));
        Assert.Equal(2, handler.Calls);
        Assert.Single(Directory.GetFiles(factory.AudioCacheDirectory, "*.mp3"));
    }

    [Fact]
    public async Task MissingTranslationOrInactivePoiReturnsNotFound()
    {
        using var handler = new SpeechTestHandler();
        await using var factory = new ApiFactory();
        await using var host = factory.WithSpeechProvider(handler);
        using var client = host.CreateClient();
        Assert.Equal(SpeechTestHandler.Mp3, await client.GetByteArrayAsync("/api/audio/2/vi"));

        await using var db = factory.OpenDatabaseContext();
        var poi = await db.Pois.SingleAsync(p => p.Id == 2);
        poi.IsActive = false;
        var translation = await db.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "ja");
        db.Translations.Remove(translation);
        await db.SaveChangesAsync();

        foreach (var path in new[] { "/api/audio/9999/vi", "/api/audio/1/ja", "/api/audio/2/vi" })
        {
            using var result = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        }
        Assert.Equal(1, handler.Calls);
    }

    private static async Task SetVietnameseTextAsync(ApiFactory factory, string text)
    {
        await using var db = factory.OpenDatabaseContext();
        var translation = await db.Translations.SingleAsync(t => t.PoiId == 1 && t.Language == "vi");
        translation.Text = text;
        await db.SaveChangesAsync();
    }

    private static async Task AssertUnavailableAsync(HttpResponseMessage result)
    {
        Assert.Equal(HttpStatusCode.ServiceUnavailable, result.StatusCode);
        using var body = JsonDocument.Parse(await result.Content.ReadAsStringAsync());
        var property = Assert.Single(body.RootElement.EnumerateObject().ToArray());
        Assert.Equal("message", property.Name);
        Assert.Equal("Dịch vụ tạo âm thanh tạm thời không khả dụng.", property.Value.GetString());
    }
}
