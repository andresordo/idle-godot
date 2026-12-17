using System.Collections.Immutable;

namespace Idle.Simulation.Content;

public sealed record DialogueDefinition
{
    internal DialogueDefinition(DialogueId id, string speaker, ImmutableArray<string> lines)
    {
        Id = id;
        Speaker = speaker;
        Lines = lines;
    }

    public DialogueId Id { get; }

    public string Speaker { get; }

    public ImmutableArray<string> Lines { get; }
}
