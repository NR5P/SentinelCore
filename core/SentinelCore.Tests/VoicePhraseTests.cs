using System.Globalization;
using System.Text.Json;
using SentinelCore.Web;
using Xunit;

namespace SentinelCore.Tests;

// The C# copy of the phrase rules (the ask box's "remind me to..." and calendar requests) against
// the same cases the dashboard, iPhone and Android copies are held to - core/docs/voice-phrase-cases.json.
public sealed class VoicePhraseTests
{
    private static readonly string? CasesPath = FindCases();

    private static string? FindCases()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var path = Path.Combine(directory.FullName, "docs", "voice-phrase-cases.json");
            if (File.Exists(path)) return path;
            directory = directory.Parent;
        }
        return null;
    }

    public static TheoryData<string, string, string?> Cases()
    {
        var data = new TheoryData<string, string, string?>();
        if (CasesPath is null) return data;
        using var document = JsonDocument.Parse(File.ReadAllText(CasesPath));
        foreach (var c in document.RootElement.GetProperty("cases").EnumerateArray())
            data.Add(c.GetProperty("say").GetString()!, c.GetProperty("title").GetString()!,
                c.GetProperty("due").ValueKind == JsonValueKind.Null ? null : c.GetProperty("due").GetString());
        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryPhrase_MeansWhatItMeansOnThePhones(string say, string title, string? due)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(CasesPath!));
        var zone = TimeZoneInfo.FindSystemTimeZoneById(document.RootElement.GetProperty("timeZone").GetString()!);
        var now = DateTimeOffset.Parse(document.RootElement.GetProperty("now").GetString()!, CultureInfo.InvariantCulture);
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;

        var phrase = VoicePhrase.Parse(say, local);

        Assert.Equal(title, phrase.Title);
        Assert.Equal(due, VoicePhrase.DueField(phrase, zone));
    }

    [Fact]
    public void TheSharedCasesAreFound() => Assert.NotNull(CasesPath);
}
