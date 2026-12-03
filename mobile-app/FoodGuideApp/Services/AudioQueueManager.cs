using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace FoodGuideApp.Services;

// Công dụng: quản lý hàng chờ audio của app.
// - Phát audio tuần tự, không chồng nhau
// - Chống enqueue trùng do GPS rung
// - Cooldown sau khi phát để tránh đọc lặp
// - Bỏ job quá cũ hoặc không còn hợp lệ
// - Xin audio focus trước khi phát
// - Tự dừng audio hiện tại khi hệ thống báo mất audio focus
public class AudioQueueManager
{
    private readonly Channel<AudioJob> _channel;
    private readonly ConcurrentDictionary<string, DateTime> _recentQueued;
    private readonly ConcurrentDictionary<string, DateTime> _recentPlayed;

    // Thời gian chống enqueue trùng
    private readonly TimeSpan _duplicateWindow = TimeSpan.FromSeconds(10);

    // Thời gian cooldown sau khi đã phát xong
    private readonly TimeSpan _playCooldown = TimeSpan.FromSeconds(20);

    // Job chờ quá lâu thì bỏ
    private readonly TimeSpan _staleJobWindow = TimeSpan.FromSeconds(15);

    // Giữ cache dedupe vừa đủ để tránh phình bộ nhớ khi tracking lâu.
    private readonly TimeSpan _dedupeRetention = TimeSpan.FromMinutes(5);

    private readonly NarrationPlaybackService _narration;

    private CancellationTokenSource? _currentSpeakCts;
    private string? _currentPlayingKey;
    private bool _isProcessing = false;
    private readonly object _lock = new();

    // Callback từ MainPage để kiểm tra POI còn hợp lệ không
    // Ví dụ:
    // audioManager.IsStillRelevant = poiId => nearestPoiId == poiId;
    public Func<int, bool>? IsStillRelevant { get; set; }

    // Công dụng: báo cho UI khi TTS thật sự bắt đầu / kết thúc (xong, bị dừng hoặc lỗi).
    public event Action<AudioJob, TimeSpan?>? PlaybackStarted;
    public event Action<TimeSpan>? PlaybackProgress;
    public event Action<AudioJob, TimeSpan?>? PlaybackEnded;

    // Công dụng: khởi tạo queue audio, bộ nhớ chống trùng,
    // và gắn sự kiện mất audio focus để dừng audio hiện tại.
    public AudioQueueManager(NarrationPlaybackService narration)
    {
        _channel = Channel.CreateUnbounded<AudioJob>();
        _recentQueued = new ConcurrentDictionary<string, DateTime>();
        _recentPlayed = new ConcurrentDictionary<string, DateTime>();
        _narration = narration;
    }

    // Công dụng: khởi động worker nền để đọc queue và phát audio tuần tự.
    // Chỉ chạy 1 lần.
    public void Start()
    {
        lock (_lock)
        {
            if (_isProcessing) return;

            _isProcessing = true;
            _ = Task.Run(ProcessQueueAsync);
        }
    }

    // Công dụng: thêm 1 audio job vào hàng chờ.
    // - Bỏ nếu text rỗng
    // - Bỏ nếu vừa enqueue trùng
    // - Bỏ nếu vừa mới phát xong và còn cooldown
    public async Task EnqueueAsync(AudioJob job)
    {
        if (job == null)
            return;

        string key = BuildKey(job);
        var now = DateTime.UtcNow;

        PruneDedupeCache(now);

        // Chống queue thêm đúng POI/ngôn ngữ đang phát.
        if (string.Equals(_currentPlayingKey, key, StringComparison.OrdinalIgnoreCase))
        {
            System.Diagnostics.Debug.WriteLine($"[AUDIO] Skip đang phát: {key}");
            return;
        }

        // Chống enqueue trùng liên tục do GPS rung
        if (_recentQueued.TryGetValue(key, out var lastQueued))
        {
            if (now - lastQueued < _duplicateWindow)
            {
                System.Diagnostics.Debug.WriteLine($"[AUDIO] Skip enqueue trùng: {key}");
                return;
            }
        }

        // Chống phát lại quá sớm sau khi vừa phát xong
        if (_recentPlayed.TryGetValue(key, out var lastPlayed))
        {
            if (now - lastPlayed < _playCooldown)
            {
                System.Diagnostics.Debug.WriteLine($"[AUDIO] Skip cooldown: {key}");
                return;
            }
        }

        _recentQueued[key] = now;

        await _channel.Writer.WriteAsync(job);
        System.Diagnostics.Debug.WriteLine($"[AUDIO] Enqueued | {key}");
    }

    private async Task ProcessQueueAsync()
    {
        await foreach (var job in _channel.Reader.ReadAllAsync())
        {
            if (DateTime.UtcNow - job.CreatedAt > _staleJobWindow ||
                IsStillRelevant?.Invoke(job.PoiId) == false)
                continue;

            var key = BuildKey(job);
            using var playback = new CancellationTokenSource();
            lock (_lock)
            {
                _currentPlayingKey = key;
                _currentSpeakCts = playback;
            }

            var started = false;
            TimeSpan? duration = null;
            try
            {
                var result = await _narration.PlayAsync(job.PoiId, job.Language, job.Text, total =>
                {
                    started = true;
                    PlaybackStarted?.Invoke(job, total);
                }, position => PlaybackProgress?.Invoke(position), playback.Token,
                    () => IsStillRelevant?.Invoke(job.PoiId) != false);

                duration = result.Played;
                if (result.Status == NarrationStatus.Completed)
                    _recentPlayed[key] = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AUDIO ERROR] {ex}");
            }
            finally
            {
                lock (_lock)
                {
                    _currentSpeakCts = null;
                    _currentPlayingKey = null;
                }

                if (started)
                    PlaybackEnded?.Invoke(job, duration);
            }
        }
    }

    // Công dụng: tạo key duy nhất cho từng audio job theo POI + ngôn ngữ
    private string BuildKey(AudioJob job)
    {
        string language = (job.Language ?? "vi").Trim().ToLowerInvariant();
        return $"{job.PoiId}_{language}";
    }

    // Công dụng: dọn các mốc dedupe cũ để queue chạy lâu không giữ dữ liệu không cần thiết.
    private void PruneDedupeCache(DateTime now)
    {
        foreach (var item in _recentQueued)
        {
            if (now - item.Value > _dedupeRetention)
            {
                _recentQueued.TryRemove(item.Key, out _);
            }
        }

        foreach (var item in _recentPlayed)
        {
            if (now - item.Value > _dedupeRetention)
            {
                _recentPlayed.TryRemove(item.Key, out _);
            }
        }
    }

    public void StopCurrent()
    {
        lock (_lock)
        {
            _currentSpeakCts?.Cancel();
        }
    }

    // Công dụng: xóa toàn bộ audio còn đang chờ trong queue.
    public void ClearQueue()
    {
        while (_channel.Reader.TryRead(out _))
        {
        }
    }

    // Công dụng: dừng audio hiện tại và xóa toàn bộ hàng chờ.
    // Dùng khi người dùng dừng theo dõi.
    public void StopAll()
    {
        StopCurrent();
        ClearQueue();
    }
}
