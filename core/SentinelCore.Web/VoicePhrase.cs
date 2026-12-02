using System.Globalization;
using System.Text.RegularExpressions;

namespace SentinelCore.Web;

// A spoken or typed reminder split into what to do and when: "add a reminder to walk the dog
// tomorrow at 1" is "Walk the dog", due tomorrow at 1 PM - by plain rules, no model, so it is
// instant and exact.
//
// The fourth copy of the same rules: wwwroot/voice-phrase.js (the dashboard's mic button),
// ios/OrganizerKit VoicePhrase.swift and android organizer/VoicePhrase.kt. All four test suites
// read core/docs/voice-phrase-cases.json, so a phrase means the same thing wherever it was said
// or typed. Change them together. This one serves the dashboard's ask box (ChatCommands), where
// "remind me to..." and "add ... to my calendar" are carried out rather than answered.
public static class VoicePhrase
{
    public sealed record Result(string Title, DateTime? Due, bool HasTime);

    // Morning, afternoon, evening and night as clock hours - Apple Reminders' choices.
    private static readonly Dictionary<string, int> PeriodHours = new()
    {
        ["morning"] = 9, ["afternoon"] = 14, ["evening"] = 18, ["night"] = 20, ["tonight"] = 20
    };

    private static readonly Dictionary<string, int> NumberWords = new()
    {
        ["a"] = 1, ["an"] = 1, ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6,
        ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10, ["eleven"] = 11, ["twelve"] = 12,
        ["fifteen"] = 15, ["twenty"] = 20, ["thirty"] = 30, ["forty-five"] = 45, ["forty five"] = 45, ["ninety"] = 90
    };

    private static readonly string[] Weekdays = ["sunday", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday"];
    private static readonly string[] Months = ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    private const string Number = @"(half an|an?|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|fifteen|twenty|thirty|forty[- ]five|ninety|\d+)";
    private const RegexOptions Opts = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Relative = new(@"\b(?:in|within)\s+" + Number + @"\s+(minutes?|mins?|hours?|hrs?|days?|weeks?)\b", Opts);
    private static readonly Regex Day = new(@"\b(?:(?:on|by|this|next)\s+)?(today|tonight|tomorrow|sunday|monday|tuesday|wednesday|thursday|friday|saturday)(?:\s+(morning|afternoon|evening|night))?\b", Opts);
    private static readonly Regex ThisPeriod = new(@"\bthis\s+(morning|afternoon|evening)\b", Opts);
    private static readonly Regex MonthDate = new(@"\b(?:(?:on|by)\s+)?(january|february|march|april|may|june|july|august|september|october|november|december|jan|feb|mar|apr|jun|jul|aug|sept|sep|oct|nov|dec)\.?\s+(\d{1,2})(?:st|nd|rd|th)?\b", Opts);
    private static readonly Regex OrdinalDay = new(@"\b(?:(?:on|by)\s+)?the\s+(\d{1,2})(?:st|nd|rd|th)\b", Opts);
    private static readonly Regex MeridiemTime = new(@"\b(?:(?:at|by|around)\s+)?(\d{1,2})(?::(\d{2}))?\s*([ap])\.?\s?m\b\.?", Opts);
    private static readonly Regex AtTime = new(@"\b(?:at|by|around)\s+(\d{1,2})(?::(\d{2}))?(?:\s*o'?clock)?\b", Opts);
    private static readonly Regex NamedTime = new(@"\b(?:(?:at|by|around)\s+)?(noon|midnight)\b", Opts);
    private static readonly Regex PeriodTime = new(@"\b(?:in\s+the\s+(morning|afternoon|evening)|at\s+(night))\b", Opts);
    private static readonly Regex ClockTime = new(@"\b(\d{1,2}):(\d{2})\b", Opts);
    // "Remind me to…", "add a reminder to…": the words that mean "this is a reminder" rather than
    // what it is about.
    private static readonly Regex Lead = new(@"^\s*(?:please\s+)?(?:remind\s+me\s+(?:to\s+|that\s+)?|(?:(?:add|set|create|make|new|put)\s+(?:a\s+|an?\s+new\s+|new\s+)?)?reminder\s+(?:to\s+|that\s+|for\s+(?:me\s+to\s+)?)?)", Opts);
    private static readonly Regex Dangling = new(@"\s+(?:at|on|by|in|around|due)\s*$", Opts);
    private static readonly Regex EdgePunctuation = new(@"^[ ,.;:-]+|[ ,.;:-]+$", Opts);

    private sealed record Found(Match Match, int Start, int End)
    {
        public string? Group(int i) => Match.Groups[i].Success ? Match.Groups[i].Value.ToLowerInvariant() : null;
    }

    // `now` is the local wall-clock time in the household's zone; Due comes back in the same terms.
    public static Result Parse(string text, DateTime now)
    {
        var removed = new List<(int Start, int End)>();
        var today = now.Date;

        Found? First(Regex expression, (int Start, int End)? avoiding = null)
        {
            foreach (Match match in expression.Matches(text))
            {
                var start = match.Index;
                var end = start + match.Length;
                if (avoiding is { } a && start < a.End && end > a.Start) continue;
                return new Found(match, start, end);
            }
            return null;
        }

        Result Finish(DateTime? due, bool hasTime)
        {
            var title = text;
            foreach (var (start, end) in removed.OrderByDescending(r => r.Start))
                title = title[..start] + " " + title[end..];
            title = Lead.Replace(title, "", 1);
            title = string.Join(" ", title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            while (true)
            {
                var trimmed = EdgePunctuation.Replace(Dangling.Replace(title, ""), "");
                if (trimmed == title) break;
                title = trimmed;
            }
            if (title.Length == 0) title = text.Trim();
            if (title.Length > 0) title = char.ToUpperInvariant(title[0]) + title[1..];
            return new Result(title, due, due is not null && hasTime);
        }

        // "Half an hour" is the one fraction people say; it comes back as minutes.
        int? Amount(string? word, string unit)
        {
            if (word is null) return null;
            if (word == "half an") return unit.StartsWith('h') ? 30 : null;
            if (int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)) return n;
            return NumberWords.TryGetValue(word, out var w) ? w : null;
        }

        static DateTime RoundedToMinute(DateTime d) => new(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
        static DateTime? ValidDate(int year, int month, int day) =>
            month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month) ? new DateTime(year, month, day) : null;

        var relative = First(Relative);
        if (relative is not null && relative.Group(2) is { } relUnit)
        {
            var n = Amount(relative.Group(1), relUnit);
            if (n is { } amount)
            {
                removed.Add((relative.Start, relative.End));
                if (relative.Group(1) == "half an") return Finish(RoundedToMinute(now.AddMinutes(amount)), true);
                if (relUnit.StartsWith('m')) return Finish(RoundedToMinute(now.AddMinutes(amount)), true);
                if (relUnit.StartsWith('h')) return Finish(RoundedToMinute(now.AddHours(amount)), true);
                return Finish(today.AddDays(relUnit.StartsWith('w') ? amount * 7 : amount), false);
            }
        }

        // Which day, and a time of day the words carried with it ("tomorrow evening").
        DateTime? day = null;
        int? dayPeriod = null;
        (int Start, int End)? dayRange = null;
        Found? m;
        if ((m = First(Day)) is not null)
        {
            var word = m.Group(1)!;
            dayRange = (m.Start, m.End);
            dayPeriod = m.Group(2) is { } p ? PeriodHours[p] : null;
            if (word == "today") day = today;
            else if (word == "tonight") { day = today; dayPeriod ??= PeriodHours["tonight"]; }
            else if (word == "tomorrow") day = today.AddDays(1);
            else
            {
                var index = Array.IndexOf(Weekdays, word);
                if (index >= 0)
                {
                    var ahead = (index - (int)today.DayOfWeek + 7) % 7;
                    if (ahead == 0) ahead = 7;
                    day = today.AddDays(ahead);
                }
            }
        }
        else if ((m = First(ThisPeriod)) is not null)
        {
            dayRange = (m.Start, m.End);
            day = today;
            dayPeriod = PeriodHours[m.Group(1)!];
        }
        else if ((m = First(MonthDate)) is not null)
        {
            var name = m.Group(1)!;
            var number = int.Parse(m.Group(2)!, CultureInfo.InvariantCulture);
            var month = Array.FindIndex(Months, name.StartsWith);
            var year = today.Year;
            var date = month >= 0 ? ValidDate(year, month + 1, number) : null;
            if (date is { } d)
            {
                dayRange = (m.Start, m.End);
                day = d < today ? ValidDate(year + 1, month + 1, number) : d;
            }
        }
        else if ((m = First(OrdinalDay)) is not null)
        {
            var number = int.Parse(m.Group(1)!, CultureInfo.InvariantCulture);
            if (number >= today.Day && ValidDate(today.Year, today.Month, number) is { } thisMonth)
            {
                dayRange = (m.Start, m.End);
                day = thisMonth;
            }
            else
            {
                var next = new DateTime(today.Year, today.Month, 1).AddMonths(1);
                if (ValidDate(next.Year, next.Month, number) is { } nextMonth)
                {
                    dayRange = (m.Start, m.End);
                    day = nextMonth;
                }
            }
        }
        if (dayRange is { } taken) removed.Add(taken);

        // The time of day: hour and minute, and whether AM/PM was said.
        (int Hour, int Minute, bool Certain)? time = null;
        int Int(string? s) => int.Parse(s!, CultureInfo.InvariantCulture);
        if ((m = First(MeridiemTime, dayRange)) is not null && Int(m.Group(1)) is >= 1 and <= 12)
        {
            var hour = Int(m.Group(1));
            var minute = m.Group(2) is { } mm ? Int(mm) : 0;
            time = (hour % 12 + (m.Group(3) == "p" ? 12 : 0), minute, true);
            removed.Add((m.Start, m.End));
        }
        else if ((m = First(NamedTime, dayRange)) is not null)
        {
            time = (m.Group(1) == "noon" ? 12 : 0, 0, true);
            removed.Add((m.Start, m.End));
        }
        else if ((m = First(AtTime, dayRange)) is not null && Int(m.Group(1)) <= 23)
        {
            var hour = Int(m.Group(1));
            time = (hour, m.Group(2) is { } mm ? Int(mm) : 0, hour == 0 || hour > 12);
            removed.Add((m.Start, m.End));
        }
        else if ((m = First(ClockTime, dayRange)) is not null && Int(m.Group(1)) <= 23)
        {
            var hour = Int(m.Group(1));
            time = (hour, Int(m.Group(2)), hour == 0 || hour > 12);
            removed.Add((m.Start, m.End));
        }
        else if ((m = First(PeriodTime, dayRange)) is not null)
        {
            var period = m.Group(1) ?? m.Group(2);
            time = (period is not null && PeriodHours.TryGetValue(period, out var h) ? h : 9, 0, true);
            removed.Add((m.Start, m.End));
        }
        if (time is { Minute: > 59 } t) time = (t.Hour, 0, t.Certain);

        // "At 5" is 5 PM - nobody sets a 5 AM reminder without saying so. 7 to 11 could be either.
        static int[] CandidateHours(int hour) => hour == 12 ? [12] : hour is >= 1 and <= 6 ? [hour + 12] : [hour, hour + 12];
        static int GuessHour(int hour, int? period) => period is >= 12 && hour < 12 ? hour + 12 : CandidateHours(hour)[0];
        static DateTime At(DateTime d, int hour, int minute) => d.Date.AddHours(hour).AddMinutes(minute);

        if (day is null && time is null) return Finish(null, false);
        if (day is { } onDay && time is null)
        {
            if (dayPeriod is { } period)
            {
                var date = At(onDay, period, 0);
                // "Tonight" said after 8 PM means soon, not a time already gone.
                if (date <= now && onDay == today) return Finish(RoundedToMinute(now.AddHours(1)), true);
                return Finish(date, true);
            }
            return Finish(onDay, false);
        }
        if (day is { } withDay && time is { } withTime)
        {
            var hour = withTime.Certain ? withTime.Hour : GuessHour(withTime.Hour, dayPeriod);
            return Finish(At(withDay, hour, withTime.Minute), true);
        }
        // No day: the next time the clock reads that, today or tomorrow.
        var clock = time!.Value;
        var hours = clock.Certain ? [clock.Hour] : CandidateHours(clock.Hour);
        foreach (var hour in hours)
        {
            var date = At(today, hour, clock.Minute);
            if (date > now) return Finish(date, true);
        }
        return Finish(At(today.AddDays(1), hours[0], clock.Minute), true);
    }

    // The value for a reminder's `due` field (ORGANIZER_SYNC.md), or null for none: a local time
    // with the zone's offset at that moment, or a bare date for an all-day one.
    public static string? DueField(Result phrase, TimeZoneInfo zone)
    {
        if (phrase.Due is not { } due) return null;
        if (!phrase.HasTime) return due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return LocalIso(due, zone);
    }

    public static string LocalIso(DateTime local, TimeZoneInfo zone) =>
        new DateTimeOffset(local, zone.GetUtcOffset(local)).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
}
