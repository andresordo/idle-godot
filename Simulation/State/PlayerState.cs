using System;
using System.Collections.Generic;
using Idle.Simulation.Content;

namespace Idle.Simulation.State;

public sealed class PlayerState
{
    private readonly Dictionary<SkillId, long> _skillExperience = new();
    private readonly Dictionary<ItemId, long> _itemQuantities = new();
    private readonly Dictionary<ToolSlot, ItemId> _toolBelt = new()
    {
        [ToolSlot.Axe] = Items.BronzeAxe.Id
    };

    internal PlayerState() { }

    public Activity Activity { get; internal set; } = Activity.Idle;

    public TimeSpan SkillActionProgress { get; internal set; }

    public long TotalExperience { get; private set; }

    public long GetSkillExperience(SkillId skillId) => _skillExperience.GetValueOrDefault(skillId);

    public long GetItemQuantity(ItemId itemId) => _itemQuantities.GetValueOrDefault(itemId);

    public ItemId GetEquippedTool(ToolSlot slot) => _toolBelt[slot];

    internal void ApplySkillRewards(SkillId skillId, long experience, ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(experience);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var skillExperience = checked(GetSkillExperience(skillId) + experience);
        var totalExperience = checked(TotalExperience + experience);
        var itemQuantity = checked(GetItemQuantity(itemId) + quantity);

        _skillExperience[skillId] = skillExperience;
        TotalExperience = totalExperience;
        _itemQuantities[itemId] = itemQuantity;
    }
}
