using System;
using Idle.Simulation.Content;

namespace Idle.Simulation;

public sealed class DialogueSession
{
    private readonly DialogueDefinition _definition;
    private int _lineIndex;

    public DialogueSession(DialogueDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _definition = definition;
    }

    public DialogueId DialogueId => _definition.Id;

    public string Speaker => _definition.Speaker;

    public bool HasEnded => _lineIndex >= _definition.Lines.Length;

    public string? CurrentLine => HasEnded ? null : _definition.Lines[_lineIndex];

    public void Advance()
    {
        if (!HasEnded)
            _lineIndex++;
    }

    public void End()
    {
        _lineIndex = _definition.Lines.Length;
    }
}
