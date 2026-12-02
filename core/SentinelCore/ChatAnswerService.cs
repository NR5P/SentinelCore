using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace SentinelCore;

// Shared Q&A logic used by both the Telegram bot (TelegramChatWorker) and the dashboard's own
// ask box (SentinelCore.Web/ChatEndpoints.cs, reached through POST /api/chat/ask below)
// - one place building context and calling Ollama, so the two entry points never drift apart.
public sealed class ChatAnswerService
{
    private readonly IEventStore _eventStore;
    private readonly IOllamaChatClient _chatClient;
    private readonly IOptionsMonitor<TelegramChatOptions> _chatOptionsMonitor;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<ChatAnswerService> _logger;
    private readonly IOptionsMonitor<OllamaOptions>? _ollamaOptions;

    public ChatAnswerService(
        IEventStore eventStore,
        IOllamaChatClient chatClient,
        IOptionsMonitor<TelegramChatOptions> chatOptions,
        IHostEnvironment environment,
        ILogger<ChatAnswerService> logger,
        IOptionsMonitor<OllamaOptions>? ollamaOptions = null)
    {
        _eventStore = eventStore;
        _chatClient = chatClient;
        _chatOptionsMonitor = chatOptions;
        _environment = environment;
        _logger = logger;
        _ollamaOptions = ollamaOptions;
    }

    // How many characters of event log fit the shared Ollama context window, leaving room for
    // the instructions, the question and the answer. ~3 characters per token is a deliberately
    // pessimistic guess for these lines (dates, pipes, camera names tokenize poorly).
    public static int EventLogCharacterBudget(int contextLength) =>
        Math.Max(2000, (contextLength - 1500) * 3);

    // Keeps the NEWEST events that fit the budget. Ollama silently drops whatever overflows
    // num_ctx - from the front, i.e. the instructions - so trimming here is the only way to stay
    // in control of what the model loses. Input is oldest-first and so is the result.
    public static List<AlertEventRecord> TrimToBudget(IReadOnlyList<AlertEventRecord> oldestFirst, int characterBudget)
    {
        var kept = new List<AlertEventRecord>();
        var used = 0;
        for (var i = oldestFirst.Count - 1; i >= 0; i--)
        {
            var length = TelegramChatWorker.BuildEventLog([oldestFirst[i]]).Length;
            if (used + length > characterBudget && kept.Count > 0) break;
            used += length;
            kept.Add(oldestFirst[i]);
        }
        kept.Reverse();
        return kept;
    }

    // Tried combining the full app documentation with the event log in a single prompt for
    // every question - on a small local model over CPU, ~34KB of documentation stacked on the
    // event log was slow enough (2+ minutes) to blow past the request timeout outright on some
    // questions, and on others the model quietly lost track of the event log and answered from
    // the docs alone instead. Routing each question to exactly one context source instead fixes
    // both: event questions stay as fast as they were before this feature existed, and how-to
    // questions get the full documentation without competing against event history for the
    // model's attention. The cost is a plain keyword heuristic instead of true intent
    // detection - it won't be perfect on a question that genuinely needs both, but it's right
    // for the overwhelming majority of real questions in either direction.
    // Phrases that make a question about using the app whatever else it mentions: "how do I turn
    // off alerts for the coop" names a camera and alerts, but wants the manual.
    private static readonly string[] HowToPhrases =
    [
        "how do i", "how to", "how can i", "how does", "turn on", "turn off", "enable", "disable",
        "configure", "configuration", "setting", "settings", "set up", "setup", "where is",
        "where can i", "documentation", "feature", "option"
    ];

    // Words that only make sense about what the cameras saw. They outrank the weak how-to words
    // below: on the Jetson (2026-12-02) "What is the last thing the gate camera saw?" and
    // "Explain what happened at the gate around noon" were both sent to the User Guide on the
    // strength of "what is" and "explain", and the answer told the owner to go and look at the
    // Events tab.
    private static readonly string[] EventWords =
    [
        "today", "tonight", "yesterday", "last night", "this morning", "this afternoon", "this evening",
        "morning", "afternoon", "evening", "noon", "midnight", "earlier", "recent", "recently", "last",
        "latest", "ago", "when", "happen", "happened", "happening", "saw", "see", "seen", "spotted",
        "came", "come", "arrive", "arrived", "arrival", "left", "leave", "deliver", "delivery",
        "delivered", "package", "visitor", "anyone", "anybody", "someone", "somebody", "person",
        "people", "car", "truck", "vehicle", "animal", "dog", "cat", "deer", "motion", "alert",
        "alerts", "event", "events", "triggered", "monday", "tuesday", "wednesday", "thursday",
        "friday", "saturday", "sunday", "open", "opened", "closed"
    ];

    // Asking what something is or explaining it, with nothing that points at events: "what does
    // the AI speed card show?" is about the app.
    private static readonly string[] WeakHowToPhrases = ["what is", "what does", "what are", "explain"];

    public async Task<string> AnswerAsync(string question, CancellationToken cancellationToken)
    {
        var chatOptions = _chatOptionsMonitor.CurrentValue;
        if (!chatOptions.Enabled)
            return "Chat is turned off - enable it in Settings under Telegram Chat.";

        var systemPrompt = LooksLikeHowToQuestion(question)
            ? BuildDocsPrompt(question)
            : await BuildEventLogPromptAsync(chatOptions, cancellationToken);

        var answer = await _chatClient.AskAsync(systemPrompt, question, cancellationToken);
        return answer.Length > 4000 ? answer[..4000] : answer;
    }

    // Public so the routing can be tested on its own. A question goes to exactly one context: the
    // User Guide for how-to phrasing, otherwise the event log - which is also the default, since
    // what the cameras saw is what the box is mostly asked about.
    public static bool LooksLikeHowToQuestion(string question)
    {
        var lowered = " " + Regex.Replace(question.ToLowerInvariant(), @"[^a-z0-9' ]+", " ") + " ";
        bool Has(string phrase) => lowered.Contains(" " + phrase + " ", StringComparison.Ordinal);

        if (HowToPhrases.Any(Has)) return true;
        if (EventWords.Any(Has)) return false;
        return WeakHowToPhrases.Any(Has);
    }

    // Motion triggers the AI looked at and found nothing in ("No person, vehicle, or animal
    // detected."). On the Jetson they were half of a day's log, crowding out what actually
    // happened; they are summarised as a count per camera instead, so "how many times did the coop
    // camera go off" still has its answer.
    public static bool FoundNothing(AlertEventRecord e) =>
        string.Equals(e.EventType, "none", StringComparison.OrdinalIgnoreCase) && e.NotificationRecommended != true;

    public static string NothingFoundSummary(IReadOnlyList<AlertEventRecord> nothingFound) =>
        nothingFound.Count == 0
            ? ""
            : "Also, motion set off these cameras but nothing was found in the picture (wind, shadows, light changes): " +
              string.Join(", ", nothingFound.GroupBy(e => e.Camera).Select(g => $"{g.Key} {g.Count()} time{(g.Count() == 1 ? "" : "s")}")) + ".";

    private async Task<string> BuildEventLogPromptAsync(TelegramChatOptions chatOptions, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.Now;
        var events = await _eventStore.GetEventsAsync(now.AddDays(-chatOptions.LookbackDays), now, cancellationToken);

        var completed = events
            .Where(e => string.Equals(e.Status, "completed", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var nothingFound = completed.Where(FoundNothing).ToList();
        var recent = completed
            .Where(e => !FoundNothing(e))
            .OrderByDescending(e => e.OccurredAt)
            .Take(chatOptions.MaxEventsInContext)
            .OrderBy(e => e.OccurredAt)
            .ToList();
        var contextLength = _ollamaOptions?.CurrentValue.ContextLength ?? new OllamaOptions().ContextLength;
        var fitted = TrimToBudget(recent, EventLogCharacterBudget(contextLength));
        if (fitted.Count < recent.Count)
            _logger.LogInformation(
                "Chat event log trimmed to the newest {Kept} of {Total} events to fit the {Context}-token context",
                fitted.Count, recent.Count, contextLength);
        recent = fitted;

        // Same day-of-week + ISO-date + 24h-time format BuildEventLog uses for each event line -
        // a small local model asked "did this happen today" has to compare this date against
        // each log line's date, and it's much more reliable at getting that right when both
        // sides are the exact same string shape than when it has to parse two different date
        // formats (confirmed the hard way: with mismatched formats, it once answered about
        // yesterday's events as if they were today's).
        return $"""
            You are an assistant for a home security AI camera system called Sentinel Core. Today's date
            and time is {now:dddd yyyy-MM-dd HH:mm} ({now:zzz} offset). Answer the user's question using
            ONLY the event log below, which covers the last {chatOptions.LookbackDays} day(s) up to now -
            each line starts with its own date in the same format as today's date above. When the
            question refers to "today", "yesterday", or a specific day, compare the log line's date
            against today's date above exactly - don't assume every line in the log happened today.
            Times of day: morning is 05:00-11:59, afternoon 12:00-16:59, evening 17:00-20:59, night
            21:00-04:59, and "last night" runs from yesterday evening to this morning - only use lines
            whose time falls in the part of the day asked about. Mention every relevant event in the
            log, not just the first one. Reply concisely and conversationally, no markdown. If the log
            doesn't contain the answer, say so plainly instead of guessing.

            Event log:
            {TelegramChatWorker.BuildEventLog(recent)}
            {NothingFoundSummary(nothingFound)}
            """;
    }

    private string BuildDocsPrompt(string question) => $"""
        You are an assistant for a home security AI camera system called Sentinel Core. Answer the
        user's question about how to use or configure the app using ONLY the documentation excerpt
        below (pulled from the full User Guide based on the question). Reply concisely and
        conversationally, no markdown. If the excerpt doesn't cover it, say so plainly instead of
        guessing.

        App documentation excerpt:
        {SelectRelevantSections(ReadDocs(), question)}
        """;

    private static readonly string[] Stopwords =
    [
        "the", "a", "an", "is", "are", "do", "does", "did", "to", "of", "in", "on", "for", "and",
        "or", "what", "how", "this", "that", "my", "your", "can", "you", "me", "about"
    ];

    // The full User Guide is ~34KB - confirmed too much for a small local model to process
    // quickly even alone (still took over 3 minutes on modest CPU hardware). Splitting it into
    // its numbered sections and keeping only the ones that actually share words with the
    // question keeps the prompt small while still surfacing genuinely relevant content, rather
    // than an arbitrary character cutoff that would randomly favor whichever sections happen to
    // come first regardless of what was actually asked.
    private static string SelectRelevantSections(string docs, string question)
    {
        if (docs == "(no documentation available)") return docs;

        var sections = Regex.Split(docs, @"(?=^## \d+\.)", RegexOptions.Multiline)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
        if (sections.Count == 0) return docs;

        var questionWords = Regex.Matches(question.ToLowerInvariant(), "[a-z]{3,}")
            .Select(m => m.Value)
            .Where(w => !Stopwords.Contains(w))
            .ToHashSet();

        // A heading match is a far stronger topical signal than a body match - every section
        // briefly cross-references several others (e.g. "Known Vehicles... see section 10"),
        // which without this weighting let a long, loosely-related section (Settings, which
        // mentions nearly everything in passing) regularly outscore the one section that's
        // actually about the question.
        var scored = sections
            .Select(section =>
            {
                var newlineIndex = section.IndexOf('\n');
                var heading = newlineIndex < 0 ? section : section[..newlineIndex];
                var headingMatches = questionWords.Count(w => heading.Contains(w, StringComparison.OrdinalIgnoreCase));
                var bodyMatches = questionWords.Count(w => section.Contains(w, StringComparison.OrdinalIgnoreCase));
                return (section, score: headingMatches * 5 + bodyMatches);
            })
            .OrderByDescending(x => x.score)
            .ToList();

        var top = scored.Take(2).Where(x => x.score > 0).Select(x => x.section).ToList();
        // Nothing shared even one word with the question - fall back to the overview section
        // (always first) rather than guessing further.
        if (top.Count == 0) top = [sections[0]];

        // A firm ceiling on top of picking fewer/smaller sections - some sections (Settings,
        // Prompt Profiles, rate-limiting) are individually large enough that even one or two of
        // them can still be a lot for this model. Trimming the lowest-priority section rather
        // than the highest-priority one keeps whatever's most relevant intact.
        const int maxCombinedLength = 4000;
        var combined = string.Join("\n", top);
        return combined.Length > maxCombinedLength ? combined[..maxCombinedLength] : combined;
    }

    // Read fresh on every question rather than cached - matches this app's existing "no
    // caching, always re-verify" approach for other optional file-backed context (LicenseStatus,
    // AppSettingsFile). A missing/unreadable guide never fails the question, it's just absent
    // from the context the model sees.
    private string ReadDocs()
    {
        try
        {
            var path = Path.Combine(_environment.ContentRootPath, "..", "docs", "USER_GUIDE.md");
            return File.Exists(path) ? File.ReadAllText(path) : "(no documentation available)";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read USER_GUIDE.md for chat context - continuing without it.");
            return "(no documentation available)";
        }
    }
}
