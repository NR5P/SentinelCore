using System.Collections.Concurrent;

namespace SentinelCore.Web;

// Which cameras' trigger detection is temporarily on the MAIN stream because their derived
// low-resolution stream failed to open, and when to try the low one again.
//
// This used to be a permanent, process-lifetime latch, and that is what went wrong: the gate
// camera's 2:01 AM nightly reboot answers the substream with "404 Not Found" for a moment, which
// reads exactly like "this camera has no substream". On 2026-11-22 it latched, and for the next
// nine days the gate's watcher decoded the 4K main stream at 25 fps for motion detection - ~480 MB
// of RAM instead of ~270, and the standing-latency risk the substream exists to avoid - while the
// substream itself was working fine the whole time. HlsStreamManager already retries its own
// low-res fallback every 10 minutes; this does the same for detection, backing off so a camera
// that really has no substream only pays a few seconds of restart every few hours.
public sealed class SubstreamFallback
{
    public static readonly TimeSpan FirstRetry = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan LongestRetry = TimeSpan.FromHours(6);

    private sealed record Entry(DateTimeOffset RetryAt, TimeSpan Interval);

    private readonly ConcurrentDictionary<Guid, Entry> _entries = new();

    // True while detection should stay on the main stream (the substream failed and it isn't
    // time to try it again yet).
    public bool UseMainStream(Guid cameraId, DateTimeOffset now) =>
        _entries.TryGetValue(cameraId, out var entry) && now < entry.RetryAt;

    // A session running on the main stream because of a failure, whose wait is over - the caller
    // restarts it so the next session tries the substream again.
    public bool DueForRetry(Guid cameraId, DateTimeOffset now) =>
        _entries.TryGetValue(cameraId, out var entry) && now >= entry.RetryAt;

    // The substream failed (again). The wait doubles each consecutive time, up to LongestRetry.
    // Returns the wait, for the log line.
    public TimeSpan RecordFailure(Guid cameraId, DateTimeOffset now)
    {
        var entry = _entries.AddOrUpdate(
            cameraId,
            _ => new Entry(now + FirstRetry, FirstRetry),
            (_, previous) =>
            {
                var interval = TimeSpan.FromTicks(Math.Min(previous.Interval.Ticks * 2, LongestRetry.Ticks));
                return new Entry(now + interval, interval);
            });
        return entry.Interval;
    }

    // The substream delivered frames: forget the failure history entirely.
    public void RecordSuccess(Guid cameraId) => _entries.TryRemove(cameraId, out _);
}
