using System.Collections.Concurrent;

namespace SentinelCore.Web;

// Tiles for cameras with no live stream running (HlsStreamManager.GetColdThumbnailAsync). One grab
// per camera at a time, shared by every request that arrives while it runs, and kept for MaxAge so
// a wall kiosk refreshing every few seconds - or four phones opening the Live tab together - costs
// one ffmpeg run per camera per MaxAge rather than one per request. A failed grab (camera offline)
// is remembered for FailureAge so an unreachable camera isn't retried on every refresh either.
public sealed class ColdThumbnailCache(Func<Camera, CancellationToken, Task<byte[]?>> capture, TimeProvider time)
{
    // Tile-sized: the kiosk's tiles and the apps' posters are a few hundred pixels across.
    public const int Width = 640;
    public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan FailureAge = TimeSpan.FromSeconds(10);

    private sealed record Entry(Task<byte[]?> Grab, DateTimeOffset StartedAt);

    private readonly ConcurrentDictionary<Guid, Entry> _entries = new();

    public async Task<byte[]?> GetAsync(Camera camera, CancellationToken cancellationToken)
    {
        while (true)
        {
            var now = time.GetUtcNow();
            if (_entries.TryGetValue(camera.Id, out var entry) && !Expired(entry, now))
                return await entry.Grab.WaitAsync(cancellationToken);

            // Not tied to this request: someone else may be waiting on the same grab, and a caller
            // that gives up shouldn't take the picture away from the rest. The grab has its own
            // timeout (CaptureSnapshotAsync).
            var fresh = new Entry(RunAsync(camera), now);
            var won = entry is null ? _entries.TryAdd(camera.Id, fresh) : _entries.TryUpdate(camera.Id, fresh, entry);
            if (won) return await fresh.Grab.WaitAsync(cancellationToken);
            // Another request started one first - loop round and share it.
        }
    }

    private bool Expired(Entry entry, DateTimeOffset now)
    {
        if (!entry.Grab.IsCompleted) return false;
        var failed = entry.Grab.IsFaulted || entry.Grab.IsCanceled || entry.Grab.Result is null;
        return now - entry.StartedAt >= (failed ? FailureAge : MaxAge);
    }

    private async Task<byte[]?> RunAsync(Camera camera)
    {
        await Task.Yield();
        try { return await capture(camera, CancellationToken.None); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return null; }
    }
}
