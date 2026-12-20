namespace Idle.Simulation.State;

public abstract record Activity
{
    private Activity() { }

    public static IdleActivity Idle { get; } = new();

    public sealed record IdleActivity : Activity;

    public sealed record Skilling(SkillActionId ActionId) : Activity;

    public sealed record Combat(CombatActionId ActionId, CombatTargetState Target) : Activity;
}
