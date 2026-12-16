using System;
using System.Collections.Generic;
using Idle.Simulation.Content;

namespace Idle.Simulation.State;

public sealed class PlayerState
{
    private readonly Dictionary<SkillId, long> _skillExperience = new();
    private readonly Dictionary<ToolSlot, ItemId> _toolBelt = new()
    {
        [ToolSlot.Axe] = Items.BronzeAxe.Id
    };

    internal PlayerState()
    {
        CurrentHealth = MaxHealth;
    }

    public int MaxHealth { get; } = 100;

    public int CurrentHealth { get; private set; }

    public InventoryState Inventory { get; } = new();

    public Activity Activity { get; internal set; } = Activity.Idle;

    public TimeSpan SkillActionProgress { get; internal set; }

    public long TotalExperience { get; private set; }

    public long GetSkillExperience(SkillId skillId) => _skillExperience.GetValueOrDefault(skillId);

    public ItemId GetEquippedTool(ToolSlot slot) => _toolBelt[slot];

    internal void TakeDamage(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        CurrentHealth -= Math.Min(amount, CurrentHealth);
    }

    internal void Heal(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        CurrentHealth += Math.Min(amount, MaxHealth - CurrentHealth);
    }

    internal void ApplySkillRewards(SkillId skillId, long experience, ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(experience);

        var skillExperience = checked(GetSkillExperience(skillId) + experience);
        var totalExperience = checked(TotalExperience + experience);

        Inventory.Add(itemId, quantity);
        _skillExperience[skillId] = skillExperience;
        TotalExperience = totalExperience;
    }
}
