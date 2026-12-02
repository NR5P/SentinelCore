using SentinelCore.Web;
using Xunit;

namespace SentinelCore.Tests;

// Tiles for cameras nobody is watching: one grab per camera however many ask, reused for a few
// seconds, and an offline camera not retried on every refresh. The wall kiosk asking every 5s for
// every camera cost the Jetson about a whole CPU core before this.
public sealed class ColdThumbnailCacheTests
{
    private static readonly Camera Gate = new(Guid.NewGuid(), "Gate", "rtsp://example/main", null, null, false, false, null, null, false, DateTimeOffset.UtcNow);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RequestsWhileAGrabRuns_ShareIt()
    {
        var release = new TaskCompletionSource<byte[]?>();
        var grabs = 0;
        var cache = new ColdThumbnailCache((_, _) => { Interlocked.Increment(ref grabs); return release.Task; }, new ManualTime());

        var waiting = Enumerable.Range(0, 5).Select(_ => cache.GetAsync(Gate, Ct)).ToList();
        release.SetResult([1, 2, 3]);
        var results = await Task.WhenAll(waiting);

        Assert.Equal(1, grabs);
        Assert.All(results, r => Assert.Equal([1, 2, 3], r));
    }

    [Fact]
    public async Task AFrameIsReused_UntilItIsOld()
    {
        var time = new ManualTime();
        var grabs = 0;
        var cache = new ColdThumbnailCache((_, _) => Task.FromResult<byte[]?>([(byte)Interlocked.Increment(ref grabs)]), time);

        Assert.Equal([1], await cache.GetAsync(Gate, Ct));
        time.Advance(ColdThumbnailCache.MaxAge - TimeSpan.FromSeconds(1));
        Assert.Equal([1], await cache.GetAsync(Gate, Ct));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal([2], await cache.GetAsync(Gate, Ct));
    }

    [Fact]
    public async Task AnOfflineCamera_IsRetriedSoonerThanAGoodFrameExpires_ButNotEveryTime()
    {
        var time = new ManualTime();
        var grabs = 0;
        var cache = new ColdThumbnailCache((_, _) => { Interlocked.Increment(ref grabs); return Task.FromResult<byte[]?>(null); }, time);

        Assert.Null(await cache.GetAsync(Gate, Ct));
        Assert.Null(await cache.GetAsync(Gate, Ct));
        Assert.Equal(1, grabs);

        time.Advance(ColdThumbnailCache.FailureAge);
        Assert.Null(await cache.GetAsync(Gate, Ct));
        Assert.Equal(2, grabs);
    }

    [Fact]
    public async Task ACallerGivingUp_DoesNotCancelTheGrabForOthers()
    {
        var release = new TaskCompletionSource<byte[]?>();
        var cache = new ColdThumbnailCache((_, _) => release.Task, new ManualTime());
        using var impatient = new CancellationTokenSource();

        var first = cache.GetAsync(Gate, impatient.Token);
        var second = cache.GetAsync(Gate, Ct);
        await impatient.CancelAsync();
        release.SetResult([9]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.Equal([9], await second);
    }

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 2, 22, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
