using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace SentinelCore;

// What the dashboard hands back so a request can be taken back: an Organizer item it made, or a
// device it switched and the state to put it back to. Round-tripped as-is.
public sealed record ChatActionUndo(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("kind")] string? Kind = null,
    [property: JsonPropertyName("on")] bool? On = null,
    [property: JsonPropertyName("name")] string? Name = null);

public sealed record ChatActionReply(string Answer, ChatActionUndo? Undo);

public interface IChatActions
{
    // Null when the text isn't a request to do something (or the dashboard can't be reached) -
    // the bot answers it as a question instead.
    Task<ChatActionReply?> TryCarryOutAsync(string text, CancellationToken cancellationToken);

    Task<string> UndoAsync(ChatActionUndo undo, CancellationToken cancellationToken);
}

// The Telegram bot's "remind me to...", "add ... to my calendar", "turn off the office lights".
// Carried out by the dashboard (ChatActions in SentinelCore.Web, where the Organizer lives) through
// /api/internal/chat/act with the shared Bridge:ApiKey - the same rules and the same result as the
// dashboard's ask box.
public sealed class DashboardChatActions(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ScheduleOptions> scheduleOptions,
    IOptionsMonitor<BridgeOptions> bridgeOptions,
    ILogger<DashboardChatActions> logger) : IChatActions
{
    public const string HttpClientName = nameof(DashboardChatActions);
    public const string Path = "/api/internal/chat/act";

    public async Task<ChatActionReply?> TryCarryOutAsync(string text, CancellationToken cancellationToken)
    {
        var reply = await SendAsync(new { text }, cancellationToken);
        return reply is { Handled: true, Answer: { } answer } ? new ChatActionReply(answer, reply.Undo) : null;
    }

    public async Task<string> UndoAsync(ChatActionUndo undo, CancellationToken cancellationToken) =>
        (await SendAsync(new { undo }, cancellationToken))?.Answer ?? "Couldn't undo that - the dashboard didn't answer.";

    private async Task<ActResponse?> SendAsync(object body, CancellationToken cancellationToken)
    {
        var baseUrl = scheduleOptions.CurrentValue.DashboardUrl.TrimEnd('/');
        using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl + Path) { Content = JsonContent.Create(body) };
        request.Headers.TryAddWithoutValidation("X-Api-Key", bridgeOptions.CurrentValue.ApiKey);
        try
        {
            using var response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("The dashboard at {BaseUrl} answered {Status} to a chat request", baseUrl, (int)response.StatusCode);
                return null;
            }
            return await response.Content.ReadFromJsonAsync<ActResponse>(JsonSerializerOptions.Web, cancellationToken);
        }
        catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException or JsonException)
                                   && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Couldn't reach the dashboard at {BaseUrl} for a chat request", baseUrl);
            return null;
        }
    }

    private sealed record ActResponse(bool Handled, string? Answer, ChatActionUndo? Undo);

    // Telegram's callback_data holds at most 64 bytes, so an undo rides on the button packed:
    // "u:o:r:<id>" (organizer reminder/event/note) or "u:d:1:<device id>" (device, back on/off).
    public static string? ToCallbackData(ChatActionUndo undo)
    {
        var packed = undo switch
        {
            { Type: "organizer", Kind: "reminder" or "event" or "note" } => $"u:o:{undo.Kind[0]}:{undo.Id}",
            { Type: "device", On: { } on } => $"u:d:{(on ? 1 : 0)}:{undo.Id}",
            _ => null
        };
        return packed is { Length: <= 64 } ? packed : null;
    }

    public static ChatActionUndo? FromCallbackData(string? data)
    {
        var parts = data?.Split(':', 4);
        if (parts is not ["u", var type, var flag, { Length: > 0 } id]) return null;
        return (type, flag) switch
        {
            ("o", "r") => new ChatActionUndo("organizer", id, "reminder"),
            ("o", "e") => new ChatActionUndo("organizer", id, "event"),
            ("o", "n") => new ChatActionUndo("organizer", id, "note"),
            ("d", "1") => new ChatActionUndo("device", id, On: true),
            ("d", "0") => new ChatActionUndo("device", id, On: false),
            _ => null
        };
    }
}
