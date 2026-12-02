using SentinelCore.Web;
using Xunit;

namespace SentinelCore.Tests;

// The trigger watcher's two memory fixes (2026-12-01): a failed substream is retried instead of
// condemning the camera to full-resolution detection forever, and the main stream's decoder is
// held to two threads.
public sealed class TriggerWatcherMemoryTests
{
    private static readonly Guid Gate = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 11, 22, 8, 1, 8, TimeSpan.Zero);

    // The 2026-11-22 incident: a 404 during the camera's 2 AM reboot latched the gate onto its 4K
    // stream for nine days. Now it goes back to the substream after ten minutes.
    [Fact]
    public void FailedSubstream_IsTriedAgainAfterTenMinutes()
    {
        var fallback = new SubstreamFallback();
        Assert.False(fallback.UseMainStream(Gate, T0));

        Assert.Equal(TimeSpan.FromMinutes(10), fallback.RecordFailure(Gate, T0));

        Assert.True(fallback.UseMainStream(Gate, T0.AddMinutes(9)));
        Assert.False(fallback.DueForRetry(Gate, T0.AddMinutes(9)));
        Assert.False(fallback.UseMainStream(Gate, T0.AddMinutes(10)));
        Assert.True(fallback.DueForRetry(Gate, T0.AddMinutes(10)));
    }

    // A camera that really has no substream backs off, so it isn't restarted every ten minutes forever.
    [Fact]
    public void RepeatedFailures_BackOff_UpToSixHours()
    {
        var fallback = new SubstreamFallback();
        var now = T0;
        var waits = new List<TimeSpan>();
        for (var i = 0; i < 8; i++)
        {
            var wait = fallback.RecordFailure(Gate, now);
            waits.Add(wait);
            now += wait;
        }

        Assert.Equal([10, 20, 40, 80, 160, 320, 360, 360], waits.Select(w => (int)w.TotalMinutes));
    }

    [Fact]
    public void Success_ClearsTheHistory()
    {
        var fallback = new SubstreamFallback();
        fallback.RecordFailure(Gate, T0);
        fallback.RecordFailure(Gate, T0.AddMinutes(10));

        fallback.RecordSuccess(Gate);

        Assert.False(fallback.UseMainStream(Gate, T0.AddMinutes(11)));
        Assert.False(fallback.DueForRetry(Gate, T0.AddMinutes(11)));
        // The next failure starts the backoff over at ten minutes.
        Assert.Equal(TimeSpan.FromMinutes(10), fallback.RecordFailure(Gate, T0.AddHours(1)));
    }

    [Fact]
    public void WithSubstream_OnlyTheMainInputIsThreadLimited()
    {
        var args = TriggerZoneMonitor.BuildFfmpegArguments(
            "rtsp://cam/h264Preview_01_sub", "rtsp://cam/h264Preview_01_main", 1, "/x/_latest.jpg", "/x/seg_%Y.ts");

        var threads = args.IndexOf("-threads");
        Assert.Equal("2", args[threads + 1]);
        // After the substream's -i and before the main stream's -i: an input option for the main decoder.
        Assert.True(threads > args.IndexOf("rtsp://cam/h264Preview_01_sub"));
        Assert.Equal("rtsp://cam/h264Preview_01_main", args[args.IndexOf("-i", threads) + 1]);
        Assert.Single(args, a => a == "-threads");
        // Snapshot and clip buffer still come from the main stream (input 1), detection from input 0.
        Assert.Equal(["0:v:0", "1:v:0", "1:v:0", "1:a?"], MapTargets(args));
        Assert.Equal("/x/seg_%Y.ts", args[^1]);
    }

    [Fact]
    public void WithoutSubstream_EverythingReadsInputZero_AndNoClipBufferWhenNotWanted()
    {
        var args = TriggerZoneMonitor.BuildFfmpegArguments(
            null, "http://cam/flv?channel0_main.bcs", 1, "/x/_latest.jpg", null);

        Assert.Equal(["-threads", "2", "-i", "http://cam/flv?channel0_main.bcs"], args.Take(4));
        // http source: no RTSP-only option anywhere.
        Assert.DoesNotContain("-rtsp_transport", args);
        Assert.Equal(["0:v:0", "0:v:0"], MapTargets(args));
        Assert.Equal("/x/_latest.jpg", args[^1]);
    }

    // 2026-12-02 on the 8 GB Jetson: the gate watcher held 220 MB and 75-80% of a core decoding its 4K
    // stream around the clock for a live frame that, with rewind on, only ever served as a fallback.
    // Without it the full-resolution stream is only copied into the clip buffer, never decoded.
    [Fact]
    public void WithoutALiveFrame_TheMainStreamIsOnlyCopiedIntoTheBuffer()
    {
        var args = TriggerZoneMonitor.BuildFfmpegArguments(
            "rtsp://cam/h264Preview_01_sub", "rtsp://cam/h264Preview_01_main", 1, null, "/x/seg_%Y.ts");

        Assert.DoesNotContain("-update", args);
        Assert.DoesNotContain("-pix_fmt", args);
        Assert.DoesNotContain("/x/_latest.jpg", args);
        // Detection from the low-res stream, then the buffer from the main stream, copied.
        Assert.Equal(["0:v:0", "1:v:0", "1:a?"], MapTargets(args));
        Assert.Equal("copy", args[args.IndexOf("-c") + 1]);
        Assert.Equal("/x/seg_%Y.ts", args[^1]);
    }

    [Theory]
    // low-res stream, clip buffer, rewind on, PTZ tracking: keep the live frame?
    [InlineData(true, true, true, false, false)]   // the Jetson's gate and coop: frames come from the buffer
    [InlineData(false, true, true, false, true)]   // no low-res stream: the main stream is decoded for detection anyway
    [InlineData(true, false, true, false, true)]   // no buffer to take frames from
    [InlineData(true, true, false, false, true)]   // rewind off: nothing fetches from the buffer
    [InlineData(true, true, true, true, true)]     // PTZ tracking steers by the live frame
    public void TheLiveFrame_IsKeptOnlyWhereSomethingNeedsIt(
        bool lowRes, bool buffer, bool rewind, bool ptzTracking, bool keepsLive) =>
        Assert.Equal(keepsLive, TriggerZoneMonitor.KeepsLiveSnapshot(lowRes, buffer, rewind, ptzTracking));

    private static List<string> MapTargets(List<string> args) =>
        args.Select((a, i) => (a, i)).Where(x => x.a == "-map").Select(x => args[x.i + 1]).ToList();
}
