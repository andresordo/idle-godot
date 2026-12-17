using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Idle.Simulation.Content;

public static partial class DialogueLoader
{
    public static DialogueDefinition Load(string json)
    {
        var data = JsonSerializer.Deserialize(json, DialogueJsonContext.Default.DialogueData)
            ?? throw new JsonException("Expected a dialogue object.");

        if (string.IsNullOrWhiteSpace(data.Id))
            throw new JsonException("Dialogue 'id' must not be blank.");

        if (string.IsNullOrWhiteSpace(data.Speaker))
            throw new JsonException($"Dialogue '{data.Id}' must have a speaker.");

        if (data.Lines.IsDefaultOrEmpty)
            throw new JsonException($"Dialogue '{data.Id}' must have at least one line.");

        for (var i = 0; i < data.Lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(data.Lines[i]))
                throw new JsonException($"Dialogue '{data.Id}' has a blank line at lines[{i}].");
        }

        return new DialogueDefinition(new DialogueId(data.Id), data.Speaker, data.Lines);
    }

    private sealed record DialogueData(string Id, string Speaker, ImmutableArray<string> Lines);

    [JsonSourceGenerationOptions(JsonSerializerDefaults.Strict,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        GenerationMode = JsonSourceGenerationMode.Metadata)]
    [JsonSerializable(typeof(DialogueData))]
    private sealed partial class DialogueJsonContext : JsonSerializerContext;
}
