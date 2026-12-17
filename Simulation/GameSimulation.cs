using System;
using System.Linq;
using Idle.Simulation.Content;
using Idle.Simulation.State;

namespace Idle.Simulation;

public sealed class GameSimulation
{
    public PlayerState Player { get; } = new();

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

        // TODO: Limit each batch to available consumables.
        var remaining = elapsed - untilCompletion;
        var (additionalActions, progressTicks) = Math.DivRem(remaining.Ticks, action.Duration.Ticks);
        var skillActionsCompleted = 1 + additionalActions;

        var previousLevel = Player.GetSkillLevel(action.SkillId);
        var lastRewardItemId = AwardSkillActions(action, skillActionsCompleted);
        var leveledUp = Player.GetSkillLevel(action.SkillId) > previousLevel;
        Player.SkillActionProgress = TimeSpan.FromTicks(progressTicks);

        return new AdvanceResult(skillActionsCompleted, lastRewardItemId, leveledUp);
    }

    private ItemId? AwardSkillActions(SkillActionDefinition action, long count)
    {
        if (action.Rewards.Length == 1)
        {
            var reward = action.Rewards[0];
            var experience = checked(count * action.Experience);
            var quantity = checked(count * reward.Quantity);
            Player.ApplySkillRewards(action.SkillId, experience, reward.ItemId, quantity);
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
                    Player.ApplySkillRewards(action.SkillId, action.Experience, reward.ItemId, reward.Quantity);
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

        Player.Activity = activity;
        Player.SkillActionProgress = TimeSpan.Zero;
    }
}
