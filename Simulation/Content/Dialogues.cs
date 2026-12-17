using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Idle.Simulation.Content;

public sealed class Dialogues
{
    private readonly FrozenDictionary<DialogueId, DialogueDefinition> _byId;

    public Dialogues(IEnumerable<DialogueDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        var dialogues = new Dictionary<DialogueId, DialogueDefinition>();
        foreach (var definition in definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (!dialogues.TryAdd(definition.Id, definition))
                throw new InvalidOperationException($"Duplicate dialogue ID '{definition.Id.Value}'.");
        }

        _byId = dialogues.ToFrozenDictionary();
    }

    public DialogueDefinition this[DialogueId id] => _byId[id];
}
