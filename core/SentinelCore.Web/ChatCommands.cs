using System.Globalization;
using System.Text.RegularExpressions;

namespace SentinelCore.Web;

// Requests typed into the dashboard's ask box that are things to DO rather than questions to
// answer: "remind me to call mom tomorrow at 5", "add the dentist to my calendar Friday at 3",
// "make a note that the gate code is changing", "turn off the office lights".
//
// Recognised by plain rules, not the AI, and on purpose. Dates and times go through VoicePhrase -
// the same rules as the Organizer's mic button on every app, held to one shared case file - so
// "Friday at 3" lands on the right day every time, which a 4B model working out dates does not
// promise. A request these rules don't recognise is simply asked as a question instead, so the
// worst a near-miss costs is an answer rather than a wrong entry on the calendar.
public static class ChatCommands
{
    public abstract record Command;
    public sealed record AddReminder(string Title, VoicePhrase.Result When) : Command;
    // Start/End are local wall-clock times; a null End means an all-day event on Start's date.
    public sealed record AddEvent(string Title, DateTime Start, DateTime? End) : Command;
    public sealed record AddNote(string Title, string Body) : Command;
    public sealed record SetDevice(string DeviceName, bool On) : Command;
    // Recognised as a request, but not enough to carry it out - said back instead of guessing.
    public sealed record NeedsMore(string Message) : Command;

    private const RegexOptions Opts = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const string Polite = @"^\s*(?:please\s+|can\s+you\s+|could\s+you\s+|would\s+you\s+)*";

    private static readonly Regex DeviceOnOffFirst = new(Polite + @"(?:turn|switch|shut)\s+(on|off)\s+(?:the\s+)?(.+?)[\s.!?]*$", Opts);
    private static readonly Regex DeviceOnOffLast = new(Polite + @"(?:turn|switch|shut)\s+(?:the\s+)?(.+?)\s+(on|off)[\s.!?]*$", Opts);

    private static readonly Regex ReminderLead = new(Polite + @"(?:remind\s+me\b|(?:add|set|create|make|new|put)\s+(?:a\s+|an?\s+new\s+|new\s+)?reminder\b|(?:new\s+)?reminder\s*(?=to\b|:))", Opts);
    // What's left in front of the task once the day is taken out of "set a reminder for Saturday
    // to clean out the coop", or of a bare "reminder: ..." / "reminder to ...".
    private static readonly Regex LeftoverReminderWords = new(@"^(?:(?:new\s+)?reminder\s*:?\s*)?(?:to\s+)", Opts);

    private static readonly Regex CalendarWords = new(@"\b(?:calendar|calender)\b", Opts);
    private static readonly Regex EventLead = new(Polite + @"(?:(?:add|put|schedule|book|create|make)\s+(?:a\s+|an\s+)?(?:new\s+)?(?:(?:event|appointment)\s+)?(?:for\s+|called\s+|named\s+)?|(?:schedule|book)\s+)", Opts);
    private static readonly Regex CalendarPhrase = new(@"\s*\b(?:to|on|in|onto|into|for)\s+(?:my|the|our|your)\s+(?:calendar|calender)\b|\s*\b(?:calendar|calender)\s*:?", Opts);
    private static readonly Regex EventStarts = new(Polite + @"(?:schedule|book)\b", Opts);
    private static readonly Regex Duration = new(@"\s*\bfor\s+(an?|one|two|three|four|five|six|\d+(?:\.\d+)?|half\s+an)\s+(hours?|hrs?|minutes?|mins?)\b", Opts);

    private static readonly Regex NoteLead = new(Polite + @"(?:(?:make|add|take|write|create|jot)\s+(?:down\s+)?(?:a\s+)?(?:new\s+)?note|note\s+(?=that\b|to\b|about\b|:|-)|note:)\s*(?:that\s+|to\s+self\s+|about\s+|saying\s+|:\s*|-\s*)?(.+)$", Opts);

    private static readonly Regex PoliteOpening = new(Polite, Opts);
    private static readonly Regex EventWords = new(@"\b(?:event|appointment)\b", Opts);
    private static readonly Regex LeadingArticle = new(@"^(?:the|a|an)\s+(?=\S)", Opts);

    public static Command? Parse(string text, DateTime now)
    {
        text = text.Trim();
        if (text.Length == 0) return null;

        if (DeviceOnOffFirst.Match(text) is { Success: true } first)
            return new SetDevice(first.Groups[2].Value.Trim(), first.Groups[1].Value.Equals("on", StringComparison.OrdinalIgnoreCase));
        if (DeviceOnOffLast.Match(text) is { Success: true } last)
            return new SetDevice(last.Groups[1].Value.Trim(), last.Groups[2].Value.Equals("on", StringComparison.OrdinalIgnoreCase));

        if (NoteLead.Match(text) is { Success: true } note)
        {
            var body = note.Groups[1].Value.Trim().TrimEnd('.');
            if (body.Length == 0) return new NeedsMore("What should the note say? Try \"make a note that the gate code is 4321\".");
            return new AddNote(NoteTitle(body), Capitalized(body));
        }

        if (ReminderLead.IsMatch(text))
        {
            var phrase = VoicePhrase.Parse(PoliteOpening.Replace(text, "", 1), now);
            var title = Capitalized(LeftoverReminderWords.Replace(phrase.Title, "", 1).Trim());
            if (title.Length == 0) return new NeedsMore("What should the reminder say? Try \"remind me to call mom tomorrow at 5\".");
            return new AddReminder(title, phrase with { Title = title });
        }

        // An action verb up front AND something that says calendar: "when is the dentist on my
        // calendar?" is a question, not a request to add one.
        if (EventLead.IsMatch(text) && (CalendarWords.IsMatch(text) || EventStarts.IsMatch(text) || EventWords.IsMatch(text)))
        {
            var minutes = 60;
            var rest = text;
            if (Duration.Match(rest) is { Success: true } duration)
            {
                minutes = DurationMinutes(duration.Groups[1].Value, duration.Groups[2].Value);
                rest = rest.Remove(duration.Index, duration.Length);
            }
            rest = CalendarPhrase.Replace(rest, " ");
            rest = EventLead.Replace(rest, "", 1);
            var phrase = VoicePhrase.Parse(rest, now);
            var title = Capitalized(LeadingArticle.Replace(phrase.Title, "", 1));
            if (phrase.Due is not { } when)
                return new NeedsMore($"Which day is \"{title}\"? Try \"add {title.ToLowerInvariant()} to my calendar Friday at 3pm\".");
            return phrase.HasTime
                ? new AddEvent(title, when, when.AddMinutes(minutes))
                : new AddEvent(title, when.Date, null);
        }

        return null;
    }

    private static int DurationMinutes(string amount, string unit)
    {
        var lowered = amount.ToLowerInvariant().Replace("  ", " ");
        double value = lowered switch
        {
            "a" or "an" or "one" => 1, "two" => 2, "three" => 3, "four" => 4, "five" => 5, "six" => 6,
            "half an" => 0.5,
            _ => double.TryParse(lowered, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 1
        };
        var minutes = unit.StartsWith("h", StringComparison.OrdinalIgnoreCase) ? value * 60 : value;
        return (int)Math.Clamp(Math.Round(minutes), 5, 60 * 24);
    }

    // The first sentence, or the first 60 characters at a word boundary - a note list shows titles.
    private static string NoteTitle(string body)
    {
        var sentence = Regex.Split(body, @"(?<=[.!?])\s").First().TrimEnd('.', '!', '?');
        if (sentence.Length > 60)
        {
            var cut = sentence.LastIndexOf(' ', 60);
            sentence = (cut > 20 ? sentence[..cut] : sentence[..60]) + "…";
        }
        return Capitalized(sentence);
    }

    private static string Capitalized(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    // Devices the chat may switch: things that are only on or off. Gates, garage doors, locks and
    // covers open the house - those stay in the Device Hub, where the control is deliberate.
    public static readonly IReadOnlySet<string> SwitchableKinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "light", "switch", "outlet", "fan" };

    // Which device a name in the request means: an exact name first ("the" and a trailing "light"
    // or "lights" ignored), then one name containing the other, then the most shared words. Null
    // when nothing matches or two match equally well.
    public static T? MatchDevice<T>(string said, IReadOnlyList<T> devices, Func<T, string> nameOf) where T : class
    {
        static string Normal(string s) =>
            Regex.Replace(Regex.Replace(s.ToLowerInvariant(), @"[^a-z0-9 ]+", " "), @"\b(?:the|my|our)\b", " ").Trim()
                .Replace("  ", " ");
        static string Bare(string s) => Regex.Replace(s, @"\s*\b(?:lights?|lamps?)$", "").Trim();
        static HashSet<string> Words(string s) =>
            s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).ToHashSet();

        var want = Normal(said);
        var exact = devices.Where(d => Normal(nameOf(d)) == want || Bare(Normal(nameOf(d))) == Bare(want)).ToList();
        if (exact.Count == 1) return exact[0];
        if (exact.Count > 1) return null;

        var containing = devices.Where(d =>
        {
            var name = Normal(nameOf(d));
            return name.Contains(want, StringComparison.Ordinal) || want.Contains(name, StringComparison.Ordinal);
        }).ToList();
        if (containing.Count == 1) return containing[0];
        if (containing.Count > 1) return null;

        var wanted = Words(want);
        var scored = devices.Select(d => (Device: d, Score: Words(Normal(nameOf(d))).Count(wanted.Contains)))
            .Where(x => x.Score > 0).OrderByDescending(x => x.Score).ToList();
        if (scored.Count == 0) return null;
        if (scored.Count > 1 && scored[0].Score == scored[1].Score) return null;
        return scored[0].Device;
    }

    // How a moment reads in a confirmation: "Thu Dec 3 at 5:00 PM", "Fri Dec 4".
    public static string Describe(DateTime when, bool hasTime, DateTime now)
    {
        var english = CultureInfo.GetCultureInfo("en-US");
        var day = when.Date == now.Date ? "today"
            : when.Date == now.Date.AddDays(1) ? "tomorrow"
            : when.ToString("ddd MMM d", english);
        return hasTime ? $"{day} at {when.ToString("h:mm tt", english)}" : day;
    }
}
