namespace FoodGuideApp.Services;

internal sealed class Mp3Player : IDisposable
{
    private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

#if ANDROID
    private readonly Android.Media.MediaPlayer player = new();

    public Mp3Player(string path)
    {
        try
        {
            player.SetAudioAttributes(new Android.Media.AudioAttributes.Builder()!
                .SetUsage(Android.Media.AudioUsageKind.Media)!
                .SetContentType(Android.Media.AudioContentType.Speech)!
                .Build());
            player.Prepared += (_, _) => ready.TrySetResult();
            player.Completion += (_, _) => finished.TrySetResult();
            player.Error += (_, args) =>
            {
                args.Handled = true;
                Fail();
            };
            player.SetDataSource(path);
            player.PrepareAsync();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public TimeSpan Duration => TimeSpan.FromMilliseconds(player.Duration);
    public TimeSpan Position => TimeSpan.FromMilliseconds(player.CurrentPosition);
    public void Play() => player.Start();

    public void Dispose()
    {
        try { player.Release(); }
        finally { player.Dispose(); }
    }
#elif IOS
    private readonly AVFoundation.AVAudioPlayer player;

    public Mp3Player(string path)
    {
        using var url = Foundation.NSUrl.FromFilename(path);
        player = AVFoundation.AVAudioPlayer.FromUrl(url)
            ?? throw new InvalidOperationException("Invalid narration audio.");
        player.FinishedPlaying += (_, args) =>
        {
            if (args.Status)
                finished.TrySetResult();
            else
                Fail();
        };
        player.DecoderError += (_, _) => Fail();
        if (!player.PrepareToPlay())
        {
            Dispose();
            throw new InvalidOperationException("Could not prepare narration audio.");
        }
        ready.TrySetResult();
    }

    public TimeSpan Duration => TimeSpan.FromSeconds(player.Duration);
    public TimeSpan Position => TimeSpan.FromSeconds(player.CurrentTime);

    public void Play()
    {
        if (!player.Play())
            throw new InvalidOperationException("Could not start narration audio.");
    }

    public void Dispose()
    {
        player.Stop();
        player.Dispose();
    }
#elif WINDOWS
    private readonly Windows.Media.Playback.MediaPlayer player = new();

    public Mp3Player(string path)
    {
        try
        {
            player.AutoPlay = false;
            player.MediaOpened += (_, _) => ready.TrySetResult();
            player.MediaEnded += (_, _) => finished.TrySetResult();
            player.MediaFailed += (_, _) => Fail();
            player.Source = Windows.Media.Core.MediaSource.CreateFromUri(new Uri(path));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public TimeSpan Duration => player.PlaybackSession.NaturalDuration;
    public TimeSpan Position => player.PlaybackSession.Position;
    public void Play() => player.Play();
    public void Dispose() => player.Dispose();
#endif

    public Task Ready => ready.Task;
    public Task Finished => finished.Task;

    private void Fail()
    {
        var error = new InvalidOperationException("Could not decode narration audio.");
        if (!ready.TrySetException(error))
            finished.TrySetException(error);
    }
}
