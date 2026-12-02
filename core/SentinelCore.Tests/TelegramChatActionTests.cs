extern alias WebHost;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SentinelCore.Web;
using Xunit;
using WebProgram = WebHost::Program;

namespace SentinelCore.Tests;

// The Telegram bot's requests-to-do: they reach the dashboard's ChatActions through
// /api/internal/chat/act (Bridge key only), and the Undo button carries what it takes back inside
// Telegram's 64-byte callback_data.
public sealed class TelegramChatActionTests : IDisposable
{
    private const string Key = "bridge-test-key";
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), $"telegram-chat-act-{Guid.NewGuid():N}");
    private readonly string _settingsPath;

    public TelegramChatActionTests()
    {
        Directory.CreateDirectory(_dataDirectory);
        _settingsPath = Path.Combine(_dataDirectory, "appsettings.json");
        File.WriteAllText(_settingsPath, $$"""
            { "Auth": { "Enabled": false }, "Bridge": { "ApiKey": "{{Key}}" }, "Schedules": { "TimeZone": "America/Chicago" } }
            """);
    }

    public void Dispose()
    {
        try { TempDirectories.Delete(_dataDirectory); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WebApplicationFactory<WebProgram> CreateFactory() => new WebApplicationFactory<WebProgram>()
        .WithWebHostBuilder(builder => builder.UseTestSettings(_settingsPath, _dataDirectory));

    private static HttpRequestMessage Act(object body, string? key = Key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/internal/chat/act") { Content = JsonContent.Create(body) };
        if (key is not null) request.Headers.Add("X-Api-Key", key);
        return request;
    }

    [Fact]
    public async Task WithoutTheBridgeKey_NothingIsDone()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var missing = await client.SendAsync(Act(new { text = "make a note that nobody should see this" }, key: null), Ct);
        using var wrong = await client.SendAsync(Act(new { text = "make a note that nobody should see this" }, key: "nope"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
    }

    [Fact]
    public async Task ARequest_IsCarriedOut_AndItsUndoWorks_WhileAQuestionIsLeftAlone()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var made = await client.SendAsync(Act(new { text = "make a note that the bot can write notes" }), Ct);
        var reply = await made.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.True(reply.GetProperty("handled").GetBoolean());
        Assert.Equal("Made a note: \"The bot can write notes\".", reply.GetProperty("answer").GetString());

        // No accounts on this install, so it lands in Family where everyone can see it.
        var store = factory.Services.GetService(typeof(IOrganizerStore)) as IOrganizerStore;
        var note = Assert.Single(await store!.GetItemsAsync(OrganizerUser.Shared, OrganizerKinds.Note, null, Ct));
        Assert.Equal(OrganizerSpaceIds.Family, note.SpaceId);

        // The undo goes through the bot's button packing and back, as it would from Telegram.
        var undo = reply.GetProperty("undo").Deserialize<ChatActionUndo>()!;
        var packed = DashboardChatActions.FromCallbackData(DashboardChatActions.ToCallbackData(undo));
        using var undone = await client.SendAsync(Act(new { undo = packed }), Ct);
        Assert.StartsWith("Undone", (await undone.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("answer").GetString());
        Assert.Empty(await store.GetItemsAsync(OrganizerUser.Shared, OrganizerKinds.Note, null, Ct));

        using var question = await client.SendAsync(Act(new { text = "what happened last night?" }), Ct);
        Assert.False((await question.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("handled").GetBoolean());
    }

    // Not the oldest admin, not a guess: the account named under Telegram Chat. On the Jetson the
    // oldest admin was someone else entirely, and the bot's first test reminder landed on her list.
    [Fact]
    public async Task EntriesGoToTheChosenAccount_EvenWhenAnotherAdminIsOlder()
    {
        File.WriteAllText(_settingsPath, $$"""
            { "Auth": { "Enabled": false }, "Bridge": { "ApiKey": "{{Key}}" }, "Schedules": { "TimeZone": "America/Chicago" },
              "TelegramChat": { "Enabled": true, "OrganizerAccount": "Admin" } }
            """);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var accounts = (IAccountStore)factory.Services.GetService(typeof(IAccountStore))!;
        await accounts.CreateAsync("melissa", "x", AccountRole.Admin, null, Ct);
        await accounts.CreateAsync("admin", "x", AccountRole.Admin, null, Ct);

        using var made = await client.SendAsync(Act(new { text = "remind me to check the bot" }), Ct);
        Assert.True((await made.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("handled").GetBoolean());

        var store = (IOrganizerStore)factory.Services.GetService(typeof(IOrganizerStore))!;
        var reminder = Assert.Single(await store.GetItemsAsync(new OrganizerUser("admin", null), OrganizerKinds.Reminder, null, Ct));
        Assert.Equal("personal:admin", reminder.SpaceId);

        using var listed = await client.GetAsync("/api/settings/telegram-chat/accounts", Ct);
        var options = (await listed.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("options").EnumerateArray()
            .Select(o => o.GetProperty("value").GetString()).ToList();
        Assert.Equal(["admin", "melissa"], options);
    }

    [Theory]
    [InlineData("organizer", "reminder", null, "u:o:r:")]
    [InlineData("organizer", "event", null, "u:o:e:")]
    [InlineData("organizer", "note", null, "u:o:n:")]
    [InlineData("device", null, true, "u:d:1:")]
    [InlineData("device", null, false, "u:d:0:")]
    public void UndoButtons_FitTelegramAndComeBackTheSame(string type, string? kind, bool? on, string prefix)
    {
        var id = type == "device" ? Guid.NewGuid().ToString() : Guid.NewGuid().ToString("N");
        var undo = new ChatActionUndo(type, id, kind, on);

        var data = DashboardChatActions.ToCallbackData(undo);

        Assert.NotNull(data);
        Assert.StartsWith(prefix, data);
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(data) <= 64);
        Assert.Equal(undo, DashboardChatActions.FromCallbackData(data));
        Assert.Contains("\"callback_data\":\"" + data + "\"", TelegramChatWorker.UndoKeyboard(undo));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("u:x:1:abc")]
    [InlineData("u:o:z:abc")]
    [InlineData("something else")]
    public void UnknownButtons_UndoNothing(string? data) => Assert.Null(DashboardChatActions.FromCallbackData(data));
}
