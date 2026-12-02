using SentinelCore.Web;
using Xunit;

namespace SentinelCore.Tests;

// The ask box's requests-to-do (ChatCommands): which wordings are carried out, what they become,
// and - just as important - which stay questions for the AI.
public sealed class ChatCommandTests
{
    // Wednesday 2 December 2026, 3 PM.
    private static readonly DateTime Now = new(2026, 12, 2, 15, 0, 0);

    [Theory]
    [InlineData("remind me to call mom tomorrow at 5pm", "Call mom", "2026-12-03 17:00")]
    [InlineData("Remind me to feed the chickens at 6", "Feed the chickens", "2026-12-02 18:00")]
    [InlineData("can you remind me to take out the trash tonight", "Take out the trash", "2026-12-02 20:00")]
    [InlineData("add a reminder to renew the truck registration Friday", "Renew the truck registration", "2026-12-04")]
    [InlineData("please remind me to buy milk", "Buy milk", null)]
    // The day ahead of the task leaves a "to" behind once the day is taken out - the first
    // reminder sent to the Telegram bot came out as "To clean out the chicken coop".
    [InlineData("set a reminder for Saturday to clean out the chicken coop", "Clean out the chicken coop", "2026-12-05")]
    [InlineData("add a reminder Saturday to clean out the chicken coop", "Clean out the chicken coop", "2026-12-05")]
    [InlineData("remind me on Saturday to clean out the chicken coop", "Clean out the chicken coop", "2026-12-05")]
    [InlineData("reminder to clean out the chicken coop on Saturday", "Clean out the chicken coop", "2026-12-05")]
    public void Reminders(string said, string title, string? due)
    {
        var reminder = Assert.IsType<ChatCommands.AddReminder>(ChatCommands.Parse(said, Now));
        Assert.Equal(title, reminder.Title);
        Assert.Equal(due, reminder.When.Due is { } d ? d.ToString(reminder.When.HasTime ? "yyyy-MM-dd HH:mm" : "yyyy-MM-dd") : null);
    }

    [Theory]
    [InlineData("add the dentist to my calendar Friday at 3pm", "Dentist", "2026-12-04 15:00", "2026-12-04 16:00")]
    [InlineData("put vet appointment on the calendar tomorrow at 10am for 2 hours", "Vet appointment", "2026-12-03 10:00", "2026-12-03 12:00")]
    [InlineData("schedule haircut on Monday at 2:30pm", "Haircut", "2026-12-07 14:30", "2026-12-07 15:30")]
    [InlineData("add Christmas party to my calendar December 19", "Christmas party", "2026-12-19 00:00", null)]
    [InlineData("can you add an event for church Sunday at 10am", "Church", "2026-12-06 10:00", "2026-12-06 11:00")]
    public void CalendarEvents(string said, string title, string start, string? end)
    {
        var added = Assert.IsType<ChatCommands.AddEvent>(ChatCommands.Parse(said, Now));
        Assert.Equal(title, added.Title);
        Assert.Equal(start, added.Start.ToString("yyyy-MM-dd HH:mm"));
        Assert.Equal(end, added.End?.ToString("yyyy-MM-dd HH:mm"));
    }

    [Fact]
    public void AnEventWithNoDay_IsAskedAbout_NotGuessed() =>
        Assert.Contains("Which day", Assert.IsType<ChatCommands.NeedsMore>(ChatCommands.Parse("add dentist to my calendar", Now)).Message);

    [Theory]
    [InlineData("make a note that the gate code changes to 4321 next week", "The gate code changes to 4321 next week")]
    [InlineData("note: chickens need more feed", "Chickens need more feed")]
    [InlineData("jot down a note about calling the propane company", "Calling the propane company")]
    public void Notes(string said, string body)
    {
        var note = Assert.IsType<ChatCommands.AddNote>(ChatCommands.Parse(said, Now));
        Assert.Equal(body, note.Body);
        Assert.False(string.IsNullOrWhiteSpace(note.Title));
    }

    [Theory]
    [InlineData("turn off the office lights", "office lights", false)]
    [InlineData("Turn on fire place fan plug", "fire place fan plug", true)]
    [InlineData("please switch the office lights on", "office lights", true)]
    [InlineData("shut off the fireplace fan.", "fireplace fan", false)]
    public void Devices(string said, string device, bool on)
    {
        var command = Assert.IsType<ChatCommands.SetDevice>(ChatCommands.Parse(said, Now));
        Assert.Equal(device, command.DeviceName);
        Assert.Equal(on, command.On);
    }

    // Questions stay questions - the AI answers them from the event log or the User Guide.
    [Theory]
    [InlineData("When is the dentist on my calendar?")]
    [InlineData("did someone turn off the lights?")]
    [InlineData("What did the gate camera see today?")]
    [InlineData("How do I turn off alerts for the chicken coop?")]
    [InlineData("was there a reminder to call mom")]
    [InlineData("what happened last night")]
    public void QuestionsAreNotCommands(string said) => Assert.Null(ChatCommands.Parse(said, Now));

    private sealed record Device(string Name);

    [Theory]
    [InlineData("office lights", "Office lights")]
    [InlineData("the office light", "Office lights")]
    [InlineData("fire place fan", "Fire place fan plug")]
    [InlineData("fireplace fan", "Fire place fan plug")]
    [InlineData("garage", null)]
    [InlineData("lights", "Office lights")]
    public void DeviceNamesMatch(string said, string? expected)
    {
        Device[] devices = [new("Office lights"), new("Fire place fan plug"), new("gate-esp32")];
        Assert.Equal(expected, ChatCommands.MatchDevice(said, devices, d => d.Name)?.Name);
    }

    [Fact]
    public void TwoEquallyGoodMatches_AreNotGuessedBetween()
    {
        Device[] devices = [new("Office lights"), new("Porch lights")];
        Assert.Null(ChatCommands.MatchDevice("lights", devices, d => d.Name));
        Assert.Equal("Porch lights", ChatCommands.MatchDevice("porch light", devices, d => d.Name)?.Name);
    }
}
