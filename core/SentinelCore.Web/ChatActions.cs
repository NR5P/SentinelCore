using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SentinelCore.Web;

// What the ask box hands back undo details for: the Organizer item it just made, or the device it
// just switched (and the state to put it back to).
public sealed record ChatUndo(string Type, string Id, string? Kind = null, bool? On = null, string? Name = null);

public sealed record ChatActionOutcome(string Answer, ChatUndo? Undo = null);

// Carries out a request ChatCommands recognised. Organizer entries go into the asking person's own
// space (Family when login is off), exactly as if they'd typed them into the app; devices go
// through the main app's Device Hub, only for kinds that are simply on or off.
public sealed class ChatActions(
    IOrganizerStore organizer,
    OrganizerPushNudger nudger,
    AppSettingsFile mainAppSettings,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<ChatActions> logger,
    TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    // Null when the text is a question - the caller asks the AI as before.
    public async Task<ChatActionOutcome?> TryCarryOutAsync(string text, OrganizerUser user, CancellationToken ct)
    {
        var zone = RecordingScheduleWorker.ResolveTimeZone(
            await mainAppSettings.GetSectionAsync<ScheduleOptions>(ScheduleOptions.SectionName, ct));
        var now = TimeZoneInfo.ConvertTime(_time.GetUtcNow(), zone).DateTime;

        return ChatCommands.Parse(text, now) switch
        {
            null => null,
            ChatCommands.NeedsMore more => new ChatActionOutcome(more.Message),
            ChatCommands.SetDevice device => await SetDeviceAsync(device, ct),
            var command => await AddToOrganizerAsync(command, user, zone, now, ct),
        };
    }

    private async Task<ChatActionOutcome> AddToOrganizerAsync(
        ChatCommands.Command command, OrganizerUser user, TimeZoneInfo zone, DateTime now, CancellationToken ct)
    {
        if (!(await OrganizerEndpoints.ReadOptionsAsync(mainAppSettings, ct)).Enabled)
            return new ChatActionOutcome("The Organizer is turned off in Settings, so there's nowhere to put that.");

        var space = user.Username is { } username ? OrganizerSpaceIds.Personal(username) : OrganizerSpaceIds.Family;
        var fields = new JsonObject { ["spaceId"] = space };
        string kind, answer;
        switch (command)
        {
            case ChatCommands.AddReminder reminder:
                kind = OrganizerKinds.Reminder;
                fields["title"] = reminder.Title;
                fields["completed"] = false;
                if (VoicePhrase.DueField(reminder.When, zone) is { } due)
                {
                    fields["due"] = due;
                    fields["allDay"] = !reminder.When.HasTime;
                }
                answer = reminder.When.Due is { } when
                    ? $"Added a reminder: \"{reminder.Title}\", {ChatCommands.Describe(when, reminder.When.HasTime, now)}."
                    : $"Added a reminder: \"{reminder.Title}\".";
                break;

            case ChatCommands.AddEvent added:
                kind = OrganizerKinds.Event;
                fields["title"] = added.Title;
                fields["timeZone"] = zone.Id;
                if (added.End is { } end)
                {
                    fields["allDay"] = false;
                    fields["start"] = VoicePhrase.LocalIso(added.Start, zone);
                    fields["end"] = VoicePhrase.LocalIso(end, zone);
                }
                else
                {
                    // An all-day event ends the morning after, the way every client writes one.
                    fields["allDay"] = true;
                    fields["start"] = added.Start.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    fields["end"] = added.Start.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                }
                answer = $"Added \"{added.Title}\" to your calendar, {ChatCommands.Describe(added.Start, added.End is not null, now)}.";
                break;

            case ChatCommands.AddNote note:
                kind = OrganizerKinds.Note;
                fields["title"] = note.Title;
                fields["body"] = note.Body;
                answer = $"Made a note: \"{note.Title}\".";
                break;

            default:
                return new ChatActionOutcome("That request isn't something the ask box can do yet.");
        }

        var id = Guid.NewGuid().ToString("N");
        var error = await ApplyAsync(user, id, kind, fields, ct);
        if (error is not null)
        {
            logger.LogWarning("Ask box could not add a {Kind}: {Error}", kind, error);
            return new ChatActionOutcome($"Couldn't add that: {error}");
        }
        return new ChatActionOutcome(answer, new ChatUndo("organizer", id, kind));
    }

    private async Task<string?> ApplyAsync(OrganizerUser user, string id, string kind, JsonObject fields, CancellationToken ct)
    {
        var clock = OrganizerClock.Server(_time.GetUtcNow());
        var change = new OrganizerChange { Id = id, Kind = kind, Fields = fields };
        foreach (var (name, _) in fields) change.Clocks[name] = clock;
        var result = await organizer.ApplyChangesAsync(user, [change], null, ct);
        if (result.Rejected.FirstOrDefault() is { } rejection) return rejection.Error;
        nudger.Changed();
        return null;
    }

    private async Task<ChatActionOutcome> SetDeviceAsync(ChatCommands.SetDevice request, CancellationToken ct)
    {
        var devices = await GetDevicesAsync(ct);
        if (devices is null) return new ChatActionOutcome("Couldn't reach the Device Hub just now.");

        var device = ChatCommands.MatchDevice(request.DeviceName, devices, d => d.Name);
        if (device is null)
        {
            var names = devices.Where(d => ChatCommands.SwitchableKinds.Contains(d.Kind)).Select(d => d.Name).ToList();
            return new ChatActionOutcome(names.Count == 0
                ? $"There's no device called \"{request.DeviceName}\" in the Device Hub."
                : $"Not sure which device \"{request.DeviceName}\" is. The ones the ask box can switch: {string.Join(", ", names)}.");
        }

        if (!ChatCommands.SwitchableKinds.Contains(device.Kind))
            return new ChatActionOutcome(
                $"{device.Name} is a {device.Kind}, and those aren't switched from the ask box - use the Device Hub for it.");
        if (!device.Enabled) return new ChatActionOutcome($"{device.Name} is turned off in the Device Hub.");

        var (sent, error) = await SendCommandAsync(device.Id, request.On, ct);
        if (!sent) return new ChatActionOutcome($"Couldn't switch {device.Name}: {error}");

        // Undo puts back what it was; a device with no known state goes back to the opposite.
        var before = device.Power switch { "on" => true, "off" => false, _ => !request.On };
        var offline = device.Available == false ? " (it shows as offline, so it may not have heard)" : "";
        return new ChatActionOutcome($"Turned {device.Name} {(request.On ? "on" : "off")}{offline}.",
            before == request.On ? null : new ChatUndo("device", device.Id.ToString(), On: before, Name: device.Name));
    }

    public async Task<ChatActionOutcome> UndoAsync(ChatUndo undo, OrganizerUser user, CancellationToken ct)
    {
        switch (undo.Type)
        {
            case "organizer" when undo.Kind is OrganizerKinds.Reminder or OrganizerKinds.Event or OrganizerKinds.Note:
                var error = await ApplyAsync(user, undo.Id, undo.Kind, new JsonObject { ["deleted"] = true }, ct);
                return new ChatActionOutcome(error is null ? "Undone - removed it again." : $"Couldn't undo that: {error}");

            case "device" when Guid.TryParse(undo.Id, out var id) && undo.On is { } on:
                var devices = await GetDevicesAsync(ct);
                var device = devices?.FirstOrDefault(d => d.Id == id);
                if (device is null || !ChatCommands.SwitchableKinds.Contains(device.Kind))
                    return new ChatActionOutcome("Couldn't undo that - the device isn't there any more.");
                var (sent, failure) = await SendCommandAsync(id, on, ct);
                return new ChatActionOutcome(sent ? $"Undone - {device.Name} is back {(on ? "on" : "off")}." : $"Couldn't undo that: {failure}");

            default:
                return new ChatActionOutcome("There's nothing to undo.");
        }
    }

    private sealed record HubDevice(Guid Id, string Name, string Kind, bool Enabled, string? Power, bool? Available);

    private async Task<IReadOnlyList<HubDevice>?> GetDevicesAsync(CancellationToken ct)
    {
        try
        {
            using var request = await CoreRequestAsync(HttpMethod.Get, "/api/devices", null, ct);
            if (request is null) return null;
            using var response = await httpClientFactory.CreateClient(nameof(ChatActions)).SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<List<HubDevice>>(JsonSerializerOptions.Web, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            logger.LogWarning(ex, "Ask box could not list Device Hub devices");
            return null;
        }
    }

    private async Task<(bool Sent, string? Error)> SendCommandAsync(Guid id, bool on, CancellationToken ct)
    {
        try
        {
            using var request = await CoreRequestAsync(HttpMethod.Post, $"/api/devices/{id}/command", new { action = on ? "on" : "off" }, ct);
            if (request is null) return (false, "the main app's API key is not configured.");
            using var response = await httpClientFactory.CreateClient(nameof(ChatActions)).SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return (true, null);
            var body = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("Ask box device command failed: {StatusCode} {Body}", (int)response.StatusCode, body);
            return (false, ErrorOf(body) ?? "the Device Hub refused.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Ask box could not reach the Device Hub");
            return (false, "the Device Hub couldn't be reached.");
        }
    }

    private static string? ErrorOf(string body)
    {
        try { return JsonNode.Parse(body)?["error"]?.GetValue<string>(); }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return null; }
    }

    private async Task<HttpRequestMessage?> CoreRequestAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var bridge = await mainAppSettings.GetSectionAsync<BridgeSettingsDto>("Bridge", ct);
        if (bridge is null || string.IsNullOrWhiteSpace(bridge.ApiKey)) return null;
        var baseUrl = (configuration["MainAppBaseUrl"] ?? "http://127.0.0.1:5080").TrimEnd('/');
        var request = new HttpRequestMessage(method, $"{baseUrl}{path}");
        if (body is not null) request.Content = JsonContent.Create(body);
        request.Headers.TryAddWithoutValidation("X-Api-Key", bridge.ApiKey);
        return request;
    }
}
