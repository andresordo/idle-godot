using System;
using Idle.Simulation.Content;
using Idle.Simulation.State;

namespace Idle.Simulation;

public sealed class GameSimulation
{
    public PlayerState Player { get; } = new();

    public void DamagePlayer(int amount) => Player.TakeDamage(amount);

    public void HealPlayer(int amount) => Player.Heal(amount);

    public void StartSkilling(SkillActionId actionId)
    {
        var action = GameContent.GetSkillAction(actionId);
        ChangeActivity(new Activity.Skilling(action.Id));
    }

    public void StartCombat(CombatActionId actionId)
    {
        ChangeActivity(new Activity.Combat(actionId));
    }

    public void StopActivity()
    {
        ChangeActivity(Activity.Idle);
    }

    public AdvanceResult Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed));

        if (elapsed == TimeSpan.Zero || Player.Activity is not Activity.Skilling skilling)
            return default;

        var action = GameContent.GetSkillAction(skilling.ActionId);
        var untilCompletion = action.Duration - Player.SkillActionProgress;
        if (elapsed < untilCompletion)
        {
            Player.SkillActionProgress += elapsed;
            return default;
        }

        // TODO: Limit each batch to available consumables and preserve the drop odds of rolling once per completed action.
        var remaining = elapsed - untilCompletion;
        var (additionalActions, progressTicks) = Math.DivRem(remaining.Ticks, action.Duration.Ticks);
        var skillActionsCompleted = 1 + additionalActions;
        var experience = checked(skillActionsCompleted * action.Experience);
        var rewardQuantity = checked(skillActionsCompleted * action.RewardQuantity);

        Player.ApplySkillRewards(action.SkillId, experience, action.RewardItemId, rewardQuantity);
        Player.SkillActionProgress = TimeSpan.FromTicks(progressTicks);

        return new AdvanceResult(skillActionsCompleted);
    }

    private void ChangeActivity(Activity activity)
    {
        if (Player.Activity == activity)
            return;

        Player.Activity = activity;
        Player.SkillActionProgress = TimeSpan.Zero;
    }
}
