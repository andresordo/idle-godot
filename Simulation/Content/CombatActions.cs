using System;
using System.Collections.Frozen;

namespace Idle.Simulation.Content;

public static class CombatActions
{
    public static readonly CombatActionDefinition Punch = new(
        new CombatActionId(1),
        Skills.Melee.Id,
        Duration: TimeSpan.FromSeconds(1.5),
        Experience: 5,
        EngagementRange: 2f,
        Reach: 1.2f);

    internal static readonly FrozenDictionary<CombatActionId, CombatActionDefinition> ById =
        new[] { Punch }.ToFrozenDictionary(action => action.Id);
}
