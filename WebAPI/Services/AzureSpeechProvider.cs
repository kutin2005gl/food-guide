using System.Net;
using System.Text;
using System.Xml.Linq;
using WebAPI.Services.Interfaces;

namespace WebAPI.Services;

public sealed class AzureSpeechProvider(
    IHttpClientFactory clients,
    string? region,
    string? subscriptionKey,
    ILogger<AzureSpeechProvider> logger) : ITtsProvider
{
    public const string ClientName = "AzureSpeech";
    private const string SubscriptionKeyHeader = "Ocp-Apim-Subscription-Key";
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(20);
    private static readonly XNamespace Ssml = "http://www.w3.org/2001/10/synthesis";

    private readonly Uri? _endpoint = !string.IsNullOrEmpty(region) && region.All(char.IsAsciiLetterOrDigit)
        ? new Uri($"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1")
        : null;

    public bool IsConfigured => _endpoint is not null && !string.IsNullOrWhiteSpace(subscriptionKey);

    public async Task<byte[]?> SynthesizeAsync(
        string text, string locale, string voice, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            return null;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);

        try
        {
            var ssml = new XElement(Ssml + "speak",
                new XAttribute("version", "1.0"),
                new XAttribute(XNamespace.Xml + "lang", locale),
                new XElement(Ssml + "voice", new XAttribute("name", voice), text));

            using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
            {
                Content = new StringContent(ssml.ToString(SaveOptions.DisableFormatting), Encoding.UTF8,
                    "application/ssml+xml")
            };
            request.Headers.Add(SubscriptionKeyHeader, subscriptionKey);
            request.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
            request.Headers.UserAgent.ParseAdd("FoodGuide-WebAPI");

            using var client = clients.CreateClient(ClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                logger.LogWarning("Azure Speech returned HTTP {StatusCode}.", (int)response.StatusCode);
                return null;
            }

            var audio = await response.Content.ReadAsByteArrayAsync(timeout.Token);
            return audio.Length > 0 ? audio : null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Azure Speech request timed out.");
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or ArgumentException or FormatException)
        {
            logger.LogWarning("Azure Speech request failed ({ErrorType}).", ex.GetType().Name);
            return null;
        }
    }
}
