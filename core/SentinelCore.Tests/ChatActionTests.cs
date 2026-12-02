using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SentinelCore.Web;
using Xunit;

namespace SentinelCore.Tests;

// The ask box carrying requests out: entries land in the asker's own Organizer space with the
// household's time zone, devices are switched through the Device Hub (never a gate), and Undo
// takes each back.
public sealed class ChatActionTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "chat-actions-" + Guid.NewGuid().ToString("N"));
    private readonly SqliteOrganizerStore _store;
    private readonly FakeHub _hub = new();
    private readonly ChatActions _actions;
    private readonly OrganizerUser _nathan = new("nathan", null);

    public ChatActionTests()
    {
        Directory.CreateDirectory(_directory);
        var settingsPath = Path.Combine(_directory, "appsettings.json");
        File.WriteAllText(settingsPath, """
            { "Schedules": { "TimeZone": "America/Chicago" }, "Bridge": { "ApiKey": "test-key" } }
            """);
        _store = new SqliteOrganizerStore(_directory);
        var nudger = new OrganizerPushNudger(() => Task.CompletedTask, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), NullLogger.Instance);
        // Wednesday 2 December 2026, 3 PM in Chicago.
        var time = new ManualTime(new DateTimeOffset(2026, 12, 2, 21, 0, 0, TimeSpan.Zero));
        _actions = new ChatActions(_store, nudger, new AppSettingsFile(settingsPath), new Factory(_hub),
            new ConfigurationBuilder().Build(), NullLogger<ChatActions>.Instance, time);
    }

    public void Dispose()
    {
        _store.Dispose();
        try { Directory.Delete(_directory, recursive: true); } catch (IOException) { }
    }

    [Fact]
    public async Task AReminder_GoesIntoTheAskersOwnSpace_InHouseholdTime_AndUndoRemovesIt()
    {
        var done = await _actions.TryCarryOutAsync("remind me to call mom tomorrow at 5pm", _nathan, CancellationToken.None);

        Assert.NotNull(done);
        Assert.Equal("Added a reminder: \"Call mom\", tomorrow at 5:00 PM.", done.Answer);
        var item = Assert.Single(await _store.GetItemsAsync(_nathan, OrganizerKinds.Reminder, null, CancellationToken.None));
        Assert.Equal("personal:nathan", item.SpaceId);
        Assert.Equal("Call mom", item.Fields["title"]!.GetValue<string>());
        Assert.Equal("2026-12-03T17:00:00-06:00", item.Fields["due"]!.GetValue<string>());
        Assert.False(item.Fields["allDay"]!.GetValue<bool>());

        Assert.Equal("organizer", done.Undo!.Type);
        var undone = await _actions.UndoAsync(done.Undo, _nathan, CancellationToken.None);
        Assert.StartsWith("Undone", undone.Answer);
        Assert.DoesNotContain(await _store.GetItemsAsync(_nathan, OrganizerKinds.Reminder, null, CancellationToken.None), i => !i.Deleted);
    }

    [Fact]
    public async Task ACalendarRequest_MakesATimedEvent()
    {
        var done = await _actions.TryCarryOutAsync("add the dentist to my calendar Friday at 3pm", _nathan, CancellationToken.None);

        Assert.Equal("Added \"Dentist\" to your calendar, Fri Dec 4 at 3:00 PM.", done!.Answer);
        var item = Assert.Single(await _store.GetItemsAsync(_nathan, OrganizerKinds.Event, null, CancellationToken.None));
        Assert.Equal("2026-12-04T15:00:00-06:00", item.Fields["start"]!.GetValue<string>());
        Assert.Equal("2026-12-04T16:00:00-06:00", item.Fields["end"]!.GetValue<string>());
        Assert.Equal("America/Chicago", item.Fields["timeZone"]!.GetValue<string>());
    }

    [Fact]
    public async Task WithLoginOff_EntriesGoToTheFamilySpace()
    {
        var done = await _actions.TryCarryOutAsync("make a note that the gate code changes next week", OrganizerUser.Shared, CancellationToken.None);

        Assert.StartsWith("Made a note", done!.Answer);
        var item = Assert.Single(await _store.GetItemsAsync(OrganizerUser.Shared, OrganizerKinds.Note, null, CancellationToken.None));
        Assert.Equal(OrganizerSpaceIds.Family, item.SpaceId);
    }

    [Fact]
    public async Task AQuestion_IsLeftForTheAi() =>
        Assert.Null(await _actions.TryCarryOutAsync("what happened last night?", _nathan, CancellationToken.None));

    [Fact]
    public async Task ALight_IsSwitched_AndUndoPutsItBack()
    {
        var done = await _actions.TryCarryOutAsync("turn off the office lights", _nathan, CancellationToken.None);

        Assert.Equal("Turned Office lights off.", done!.Answer);
        Assert.Equal((FakeHub.Light, "off"), Assert.Single(_hub.Commands));

        await _actions.UndoAsync(done.Undo!, _nathan, CancellationToken.None);
        Assert.Equal((FakeHub.Light, "on"), _hub.Commands[^1]);
    }

    [Fact]
    public async Task AGate_IsNeverOpenedFromTheAskBox()
    {
        var done = await _actions.TryCarryOutAsync("turn on the front gate", _nathan, CancellationToken.None);

        Assert.Contains("Device Hub", done!.Answer);
        Assert.Null(done.Undo);
        Assert.Empty(_hub.Commands);
    }

    [Fact]
    public async Task UndoingAGate_IsRefusedToo()
    {
        await _actions.UndoAsync(new ChatUndo("device", FakeHub.Gate.ToString(), On: true), _nathan, CancellationToken.None);
        Assert.Empty(_hub.Commands);
    }

    private sealed class FakeHub : HttpMessageHandler
    {
        public static readonly Guid Light = Guid.NewGuid();
        public static readonly Guid Gate = Guid.NewGuid();
        public List<(Guid Id, string Action)> Commands { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("test-key", request.Headers.GetValues("X-Api-Key").Single());
            var path = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && path == "/api/devices")
            {
                var devices = new[]
                {
                    new { id = Light, name = "Office lights", kind = "light", enabled = true, power = "on", available = (bool?)true },
                    new { id = Gate, name = "Front gate", kind = "gate", enabled = true, power = "off", available = (bool?)true },
                };
                return Json(JsonSerializer.Serialize(devices));
            }
            if (request.Method == HttpMethod.Post && path.EndsWith("/command", StringComparison.Ordinal))
            {
                var id = Guid.Parse(path.Split('/')[3]);
                var action = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!["action"]!.GetValue<string>();
                Commands.Add((id, action));
                return Json("""{"sent":true}""");
            }
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage Json(string body) =>
            new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class ManualTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
