using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SentinelCore;

// Free-text Q&A against Ollama, distinct from IVisionAnalysisClient which always
// sends an image and expects a fixed structured-JSON schema back.
public interface IOllamaChatClient
{
    Task<string> AskAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken);
}

public sealed class OllamaChatClient : IOllamaChatClient
{
    private readonly HttpClient _httpClient;
    private readonly IOptionsMonitor<TelegramChatOptions> _optionsMonitor;
    private readonly IOptionsMonitor<OllamaOptions> _ollamaOptions;
    private readonly ILogger<OllamaChatClient> _logger;
    private readonly bool _onJetson;

    public OllamaChatClient(
        HttpClient httpClient,
        IOptionsMonitor<TelegramChatOptions> options,
        IOptionsMonitor<OllamaOptions> ollamaOptions,
        ILogger<OllamaChatClient> logger,
        bool? onJetson = null)
    {
        _onJetson = onJetson ?? OllamaPlacement.RunningOnJetson;
        _httpClient = httpClient;
        _optionsMonitor = options;
        _ollamaOptions = ollamaOptions;
        _logger = logger;
    }

    public async Task<string> AskAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken)
    {
        var ollama = _ollamaOptions.CurrentValue;
        var pinned = OllamaPlacement.PinToGpu(ollama, _onJetson);
        var request = new
        {
            model = _optionsMonitor.CurrentValue.Model,
            stream = false,
            // Same reason as OllamaVisionClient: a thinking model would spend a minute or more on a
            // hidden scratchpad before answering on a CPU box. Ignored by models without thinking.
            think = false,
            // Ollama defaults to a small context window (often 2-4k tokens) unless told
            // otherwise, silently truncating whatever doesn't fit - confirmed the hard way once
            // the system prompt started including the full app documentation alongside the
            // event log: the model answered from the docs alone, having quietly lost the event
            // log entirely. The size is the shared Ollama:ContextLength, never a value of its
            // own: a different num_ctx than the camera alerts use makes Ollama reload the model
            // on every switch (ChatAnswerService trims the event log to fit instead).
            // On a Jetson, num_gpu too: the same placement as the alerts (OllamaPlacement).
            options = OllamaPlacement.WithPlacement(new Dictionary<string, object> { ["num_ctx"] = ollama.ContextLength }, pinned),
            // Without this a chat question resets the shared model's unload timer to Ollama's
            // 5-minute default, and the next camera alert pays to load it again.
            keep_alive = OllamaPlacement.KeepAlive(ollama, pinned),
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            }
        };

        HttpResponseMessage response;
        string responseText;
        try
        {
            response = await _httpClient.PostAsJsonAsync("api/chat", request, cancellationToken);
            responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            // A large event log or a large documentation excerpt can genuinely take longer than
            // this client's own configured timeout (TelegramChatOptions.TimeoutSeconds) to
            // process on modest CPU hardware - that's a timeout, not a bad response, so it never
            // reaches the status-code check below. Previously this exception went unhandled all
            // the way up to a raw 500 from the /api/chat/ask endpoint; a plain answer that says
            // so is a much better outcome for a feature that's explicitly "nag/inform, never
            // break" everywhere else it touches the UI.
            _logger.LogWarning(ex, "Ollama chat request timed out or failed to connect.");
            return "That took too long to answer - try a more specific question, or a shorter time range if you asked about history.";
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Ollama chat request failed: {StatusCode} {Body}", (int)response.StatusCode, responseText);
                return "I couldn't reach the analysis model just now.";
            }

            using var document = JsonDocument.Parse(responseText);
            var content = document.RootElement.GetProperty("message").GetProperty("content").GetString();
            return string.IsNullOrWhiteSpace(content) ? "I couldn't come up with an answer for that." : content.Trim();
        }
    }
}
