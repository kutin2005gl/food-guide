using System.Net;
using System.Net.Http.Headers;

namespace WebAPI.Tests;

internal sealed class SpeechTestHandler(
    Func<int, HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? respond = null) : HttpMessageHandler
{
    internal static readonly byte[] Mp3 = [0xff, 0xfb, 0x90, 0x64, 0x00];
    private int _calls;

    internal int Calls => Volatile.Read(ref _calls);

    internal static HttpResponseMessage AudioResponse() => new(HttpStatusCode.OK)
    {
        Content = new ByteArrayContent(Mp3)
        {
            Headers = { ContentType = new MediaTypeHeaderValue("audio/mpeg") }
        }
    };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var call = Interlocked.Increment(ref _calls);
        return respond?.Invoke(call, request, cancellationToken) ?? Task.FromResult(AudioResponse());
    }
}
