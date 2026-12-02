using System.Text.Json;
using System.Text.Json.Nodes;
using SentinelCore;
using Xunit;

namespace SentinelCore.Tests;

// Ollama's answer format lets an absent person/vehicle/package/animal be just {"visible": false}:
// on the Jetson the fully spelled-out form was ~290 output tokens (18 s) per alert, mostly an empty
// vehicle. The parsed result must be exactly what the long form gave, so nothing downstream changes.
public sealed class OllamaCompactAnswerTests
{
    private static readonly PromptProfile Profile = new() { SystemPrompt = "Test.", Questions = ["Q"] };

    [Fact]
    public void EachSubject_IsEitherAbsentOrFullySpelledOut()
    {
        var schema = OpenAiVisionClient.BuildJsonSchema(Profile, absentAsVisibleFalse: true);

        foreach (var subject in new[] { "person", "vehicle", "package", "animal" })
        {
            var options = schema["properties"]![subject]!["anyOf"]!.AsArray();
            Assert.Equal(2, options.Count);

            var absent = options[0]!;
            Assert.False(absent["properties"]!["visible"]!["const"]!.GetValue<bool>());
            Assert.Equal(["visible"], absent["required"]!.AsArray().Select(n => n!.GetValue<string>()));

            var present = options[1]!;
            Assert.True(present["properties"]!["visible"]!["const"]!.GetValue<bool>());
            Assert.True(present["required"]!.AsArray().Count > 1);
        }

        // The rest of the answer is unchanged.
        Assert.Equal("string", schema["properties"]!["summary"]!["type"]!.GetValue<string>());
    }

    [Fact]
    public void TheCloudProviders_KeepTheStrictForm()
    {
        var schema = OpenAiVisionClient.BuildJsonSchema(Profile);
        Assert.Null(schema["properties"]!["vehicle"]!["anyOf"]);
        Assert.Equal("boolean", schema["properties"]!["vehicle"]!["properties"]!["visible"]!["type"]!.GetValue<string>());
    }

    [Fact]
    public void AShortAnswer_ReadsBackTheSameAsTheLongOne()
    {
        const string shortAnswer = """
            {"event_type":"person_opening_gate","summary":"A person is opening the gate.","gate":{"state":"open_partially"},
             "person":{"visible":true,"location":"driveway","activity":"opening_gate","outside_vehicle":false,"description":"Blue jacket."},
             "vehicle":{"visible":false},"package":{"visible":false},"animal":{"visible":false},
             "confidence":0.95,"notification_recommended":true,"notification_reason":"Someone is opening the gate."}
            """;
        const string longAnswer = """
            {"event_type":"person_opening_gate","summary":"A person is opening the gate.","gate":{"state":"open_partially"},
             "person":{"visible":true,"location":"driveway","activity":"opening_gate","outside_vehicle":false,"description":"Blue jacket."},
             "vehicle":{"visible":false,"location":"none","orientation":"unknown","activity":"none","type":"none","color":"unknown","description":"","delivery_company":"none","delivery_company_confidence":0},
             "package":{"visible":false,"status":"none","location":"none"},"animal":{"visible":false,"description":""},
             "confidence":0.95,"notification_recommended":true,"notification_reason":"Someone is opening the gate."}
            """;
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

        var fromShort = JsonSerializer.Deserialize<VisionAnalysis>(shortAnswer, options)!;
        var fromLong = JsonSerializer.Deserialize<VisionAnalysis>(longAnswer, options)!;

        Assert.Equal(JsonSerializer.Serialize(fromLong), JsonSerializer.Serialize(fromShort));
        Assert.Equal("none", fromShort.Vehicle.Location);
        Assert.Equal("none", fromShort.Package.Status);
    }
}
