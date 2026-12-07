namespace WebAPI.Services.Interfaces;

public interface ITtsProvider
{
    bool IsConfigured { get; }

    Task<byte[]?> SynthesizeAsync(string text, string locale, string voice, CancellationToken cancellationToken);
}
