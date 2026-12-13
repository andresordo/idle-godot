using Idle.Simulation.State;

namespace Idle.Simulation;

public sealed class GameSimulation
{
    public PlayerState Player { get; } = new();

    public void StartSkilling(SkillActionId actionId)
    {
        ChangeActivity(new Activity.Skilling(actionId));
    }

    public void StartCombat(CombatActionId actionId)
    {
        ChangeActivity(new Activity.Combat(actionId));
    }

    public void StopActivity()
    {
        ChangeActivity(Activity.Idle);
    }

    private void ChangeActivity(Activity activity)
    {
        if (Player.Activity == activity)
            return;

        Player.Activity = activity;
    }
}
