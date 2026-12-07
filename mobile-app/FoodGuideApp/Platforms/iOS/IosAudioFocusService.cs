using AVFoundation;
using Foundation;

namespace FoodGuideApp.Services;

public class IosAudioFocusService : IAudioFocusService
{
    private readonly AVAudioSession session = AVAudioSession.SharedInstance();
    private NSObject? interruptionObserver;

    public event Action? FocusLost;

    public bool RequestFocus()
    {
        if (session.SetCategory(AVAudioSessionCategory.Playback) != null ||
            !session.SetActive(true, out _))
        {
            return false;
        }

        interruptionObserver = AVAudioSession.Notifications.ObserveInterruption((_, args) =>
        {
            if (args.InterruptionType == AVAudioSessionInterruptionType.Began)
                FocusLost?.Invoke();
        });
        return true;
    }

    public void AbandonFocus()
    {
        if (interruptionObserver == null)
            return;

        interruptionObserver.Dispose();
        interruptionObserver = null;
        session.SetActive(false, AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation, out _);
    }
}
