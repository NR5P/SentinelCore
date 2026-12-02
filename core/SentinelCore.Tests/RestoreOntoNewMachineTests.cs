using SentinelCore.Web;
using Xunit;

namespace SentinelCore.Tests;

// What restoring a backup onto a different machine has to say out loud. From the first real one,
// the 16 GB media box onto the 8 GB Jetson Orin Nano (2026-12-02).
public sealed class RestoreOntoNewMachineTests
{
    private static PushNotificationsSettingsDto MediaBoxPush() => new()
    {
        Enabled = true,
        Apple = new ApplePushDto { Enabled = true, PrivateKeyPath = "/home/media/sentinelcore-push-keys/AuthKey_X.p8" },
        Firebase = new FirebasePushDto { Enabled = true, ServiceAccountPath = "/home/media/sentinelcore-push-keys/firebase.json" },
    };

    [Fact]
    public void MissingPushKeyFiles_AreNamed()
    {
        var note = Assert.Single(BackupService.MissingPushKeyNotes(MediaBoxPush(), _ => false));
        Assert.Contains("/home/media/sentinelcore-push-keys/AuthKey_X.p8", note);
        Assert.Contains("/home/media/sentinelcore-push-keys/firebase.json", note);
        Assert.Contains("aren't on this machine", note);
        Assert.Contains("push relay", note);
    }

    [Fact]
    public void OnlyTheMissingOne_IsNamed()
    {
        var note = Assert.Single(BackupService.MissingPushKeyNotes(MediaBoxPush(), path => path.EndsWith(".p8")));
        Assert.DoesNotContain("AuthKey_X.p8", note);
        Assert.Contains("isn't on this machine", note);
    }

    [Fact]
    public void KeysPresent_OrDirectPushOff_SaysNothing()
    {
        Assert.Empty(BackupService.MissingPushKeyNotes(MediaBoxPush(), _ => true));

        var relayOnly = MediaBoxPush();
        relayOnly.Apple.Enabled = false;
        relayOnly.Firebase.Enabled = false;
        Assert.Empty(BackupService.MissingPushKeyNotes(relayOnly, _ => false));

        var off = MediaBoxPush();
        off.Enabled = false;
        Assert.Empty(BackupService.MissingPushKeyNotes(off, _ => false));
        Assert.Empty(BackupService.MissingPushKeyNotes(null, _ => false));
    }
}
