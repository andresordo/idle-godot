namespace Idle.Simulation.State;

public sealed class PlayerState
{
    internal PlayerState() { }

    public Activity Activity { get; internal set; } = Activity.Idle;
}
