using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using Idle.Simulation.Content;
using Idle.Simulation.State;

namespace Idle.Simulation;

public sealed class GameSimulation
{
    public event Action<Activity>? ActivityChanged;

    public PlayerState Player { get; } = new();

    public ImmutableArray<CombatTargetState> CombatTargets { get; } = StartingIsland.CreateCombatTargets();

    public void DamagePlayer(int amount) => Player.TakeDamage(amount);

    public void HealPlayer(int amount) => Player.Heal(amount);

    public bool TryMoveInventoryStack(ItemId itemId, int destinationIndex, int availableSlotCount) =>
        Player.Inventory.TryMove(itemId, destinationIndex, availableSlotCount);

    public bool TryPurchase(MerchantId merchant, ItemId itemId)
    {
        var offer = GameContent.GetOffers(merchant).FirstOrDefault(offer => offer.ItemId == itemId);
        if (offer is null || Player.OwnsItem(itemId)
            || !Player.Inventory.TryRemove(offer.CostItemId, offer.CostQuantity))
            return false;

        Player.Inventory.Add(itemId, 1);
        return true;
    }

    public bool TryEquip(ItemId itemId, EquipmentSlot slot) => Player.TryEquip(itemId, slot);

    public bool TryUnequip(EquipmentSlot slot, int destinationIndex, int availableSlotCount) =>
        Player.TryUnequip(slot, destinationIndex, availableSlotCount);

    public void StartSkilling(SkillActionId actionId)
    {
        var action = GameContent.GetSkillAction(actionId);
        if (Player.GetSkillLevel(action.SkillId) < action.RequiredLevel)
            return;

        ChangeActivity(new Activity.Skilling(action.Id));
    }

    public void StartCombat(CombatActionId actionId, CombatTargetState target, Vector3 playerPosition)
    {
        var action = GameContent.GetCombatAction(actionId);
        if (!CombatTargets.Contains(target) || target.IsEngaged || !action.IsInRange(playerPosition, target.Position))
            return;

        target.Engage(playerPosition, action.Reach);
        ChangeActivity(new Activity.Combat(action.Id, target));
    }

    public void StopActivity()
    {
        ChangeActivity(Activity.Idle);
    }

    public AdvanceResult Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed));

        if (elapsed == TimeSpan.Zero)
            return default;

        foreach (var target in CombatTargets)
            target.Advance(elapsed);

        switch (Player.Activity)
        {
            case Activity.Combat combat:
                return AdvanceCombat(GameContent.GetCombatAction(combat.ActionId), elapsed);
            case Activity.Skilling skilling:
                return AdvanceSkilling(GameContent.GetSkillAction(skilling.ActionId), elapsed);
            default:
                return default;
        }
    }

    private AdvanceResult AdvanceCombat(CombatActionDefinition action, TimeSpan elapsed)
    {
        var count = AdvanceActionProgress(elapsed, action.Duration);
        if (count == 0)
            return default;

        var previousLevel = Player.GetSkillLevel(action.SkillId);
        Player.ApplySkillRewards(action.SkillId, checked(count * action.Experience));
        return new AdvanceResult(count, null, Player.GetSkillLevel(action.SkillId) > previousLevel);
    }

    private AdvanceResult AdvanceSkilling(SkillActionDefinition action, TimeSpan elapsed)
    {
        var skillActionsCompleted = AdvanceActionProgress(elapsed, action.Duration);
        if (skillActionsCompleted == 0)
            return default;

        // TODO: Limit each batch to available consumables.
        var previousLevel = Player.GetSkillLevel(action.SkillId);
        var lastRewardItemId = AwardSkillActions(action, skillActionsCompleted);
        var leveledUp = Player.GetSkillLevel(action.SkillId) > previousLevel;
        return new AdvanceResult(skillActionsCompleted, lastRewardItemId, leveledUp);
    }

    private long AdvanceActionProgress(TimeSpan elapsed, TimeSpan duration)
    {
        var untilCompletion = duration - Player.SkillActionProgress;
        if (elapsed < untilCompletion)
        {
            Player.SkillActionProgress += elapsed;
            return 0;
        }

        var remaining = elapsed - untilCompletion;
        var (additionalActions, progressTicks) = Math.DivRem(remaining.Ticks, duration.Ticks);
        Player.SkillActionProgress = TimeSpan.FromTicks(progressTicks);
        return 1 + additionalActions;
    }

    private ItemId? AwardSkillActions(SkillActionDefinition action, long count)
    {
        if (action.Rewards.Length == 1)
        {
            var reward = action.Rewards[0];
            var experience = checked(count * action.Experience);
            var quantity = checked(count * reward.Quantity);
            Player.ApplySkillRewards(action.SkillId, experience, new ItemStack(reward.ItemId, quantity));
            return reward.ItemId;
        }

        var totalWeight = action.Rewards.Sum(reward => (long)reward.Weight);
        ItemId? lastRewardItemId = null;
        for (long i = 0; i < count; i++)
        {
            var roll = Random.Shared.NextInt64(totalWeight);
            foreach (var reward in action.Rewards)
            {
                roll -= reward.Weight;
                if (roll < 0)
                {
                    Player.ApplySkillRewards(action.SkillId, action.Experience, new ItemStack(reward.ItemId, reward.Quantity));
                    lastRewardItemId = reward.ItemId;
                    break;
                }
            }
        }

        return lastRewardItemId;
    }

    private void ChangeActivity(Activity activity)
    {
        if (Player.Activity == activity)
            return;

        if (Player.Activity is Activity.Combat combat)
            combat.Target.Disengage();

        Player.Activity = activity;
        Player.SkillActionProgress = TimeSpan.Zero;
        ActivityChanged?.Invoke(activity);
    }
}
