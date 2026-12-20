using System;
using System.Numerics;

namespace Idle.Simulation.State;

public abstract class CombatTargetState
{
    public Vector3 Position { get; protected set; }

    public abstract bool IsEngaged { get; }

    internal abstract void Engage(Vector3 playerPosition, float reach);

    internal abstract void Disengage();

    internal abstract void Advance(TimeSpan elapsed);
}
