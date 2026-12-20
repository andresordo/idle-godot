using System.Collections.Immutable;
using Idle.Simulation.State;

namespace Idle.Simulation;

internal static class StartingIsland
{
    public static ImmutableArray<CombatTargetState> CreateCombatTargets() =>
    [
        new BeeState(new(0.5f, 3f, -13.5f), periodSeconds: 8, initialPhase: 0),
        new BeeState(new(4.5f, 2.5f, -12.5f), periodSeconds: 9.5, initialPhase: 5.8),
        new BeeState(new(0.5f, 3.65f, -7.6f), periodSeconds: 7, initialPhase: 4.8)
    ];
}
