using System.Net.Http.Json;

namespace SentinelCore.Web;

public sealed record ChatQuestionRequest(string Question);

public sealed record InternalChatActRequest(string? Text, ChatUndo? Undo);

// Forwards a dashboard question into the main app's own POST /api/chat/ask, which answers
// using the same Q&A logic (ChatAnswerService) the Telegram bot already uses - reuses that
// logic rather than duplicating it here, exactly like AlertForwarder reuses the alert pipeline
// instead of re-implementing AI analysis in this project.
public static class ChatEndpoints
{
    public static void MapChatEndpoints(this WebApplication app)
    {
        app.MapPost("/api/chat/ask", async (
            ChatQuestionRequest request,
            HttpContext context,
            ChatActions actions,
            IHttpClientFactory httpClientFactory,
            AppSettingsFile mainAppSettings,
            IConfiguration configuration,
            ILogger<ChatQuestionRequest> logger,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return Results.BadRequest(new { error = "A question is required." });

            // "Remind me to...", "add ... to my calendar", "turn off the office lights": done here,
            // by rules, before anything reaches the AI. Everything else is a question as before.
            if (await actions.TryCarryOutAsync(request.Question, OrganizerEndpoints.UserOf(context), ct) is { } done)
                return Results.Ok(new { answer = done.Answer, undo = done.Undo });

            var bridge = await mainAppSettings.GetSectionAsync<BridgeSettingsDto>("Bridge", ct);
            if (bridge is null || string.IsNullOrWhiteSpace(bridge.ApiKey))
                return Results.Json(new { error = "The main app's API key is not configured." }, statusCode: 503);

            var baseUrl = (configuration["MainAppBaseUrl"] ?? "http://127.0.0.1:5080").TrimEnd('/');
            var client = httpClientFactory.CreateClient(nameof(ChatEndpoints));

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/chat/ask")
            {
                Content = JsonContent.Create(new { question = request.Question })
            };
            httpRequest.Headers.TryAddWithoutValidation("X-Api-Key", bridge.ApiKey);

            try
            {
                using var response = await client.SendAsync(httpRequest, ct);
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(ct);
                    logger.LogWarning("Chat question forward failed: {StatusCode} {Body}", (int)response.StatusCode, body);
                    return Results.Json(new { error = "Could not reach the AI just now." }, statusCode: 502);
                }

                var payload = await response.Content.ReadFromJsonAsync<ChatAnswerResponse>(cancellationToken: ct);
                return Results.Ok(new { answer = payload?.Answer ?? "No answer was returned." });
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(ex, "Could not reach the main app at {BaseUrl} to ask a question", baseUrl);
                return Results.Json(new { error = "Could not reach the main app." }, statusCode: 502);
            }
        }).RequireAuthorization();

        app.MapPost("/api/chat/undo", async (ChatUndo undo, HttpContext context, ChatActions actions, CancellationToken ct) =>
            Results.Ok(new { answer = (await actions.UndoAsync(undo, OrganizerEndpoints.UserOf(context), ct)).Answer }))
            .RequireAuthorization();

        // The Telegram bot's way in (TelegramChatWorker in the main app): the same requests, carried
        // out the same way. No login - the shared Bridge:ApiKey instead, like schedule-weather.
        // Entries go to the account chosen under Telegram Chat, or Family.
        app.MapPost("/api/internal/chat/act", async (
            InternalChatActRequest request, HttpContext http, AppSettingsFile mainAppSettings, IAccountStore accounts,
            ChatActions actions, CancellationToken ct) =>
        {
            var bridge = await mainAppSettings.GetSectionAsync<BridgeSettingsDto>("Bridge", ct);
            if (!ScheduleWeatherEndpoints.KeyMatches(bridge?.ApiKey, http.Request.Headers["X-Api-Key"].ToString()))
                return Results.Json(new { error = "Missing or invalid X-Api-Key." }, statusCode: 401);

            var owner = await OwnerAsync(mainAppSettings, accounts, ct);
            if (request.Undo is { } undo)
                return Results.Ok(new { handled = true, answer = (await actions.UndoAsync(undo, owner, ct)).Answer });
            if (string.IsNullOrWhiteSpace(request.Text) || await actions.TryCarryOutAsync(request.Text, owner, ct) is not { } done)
                return Results.Ok(new { handled = false });
            return Results.Ok(new { handled = true, answer = done.Answer, undo = done.Undo });
        });
    }

    // Settings -> Telegram Chat -> Organizer Account names the person; empty, or an account that's
    // since been deleted, means Family rather than a guess at who is texting.
    public static async Task<OrganizerUser> OwnerAsync(AppSettingsFile mainAppSettings, IAccountStore accounts, CancellationToken ct)
    {
        var chosen = (await mainAppSettings.GetSectionAsync<TelegramChatSettingsDto>("TelegramChat", ct))?.OrganizerAccount?.Trim();
        return !string.IsNullOrEmpty(chosen) && await accounts.GetByUsernameAsync(chosen, ct) is { } account
            ? new OrganizerUser(account.Username.ToLowerInvariant(), null)
            : OrganizerUser.Shared;
    }

    private sealed record ChatAnswerResponse(string? Answer);
}
