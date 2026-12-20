using System;
using System.Collections.Generic;
using Idle.Simulation.Content;

namespace Idle.Simulation.State;

public sealed class PlayerState
{
    private readonly Dictionary<SkillId, long> _skillExperience = new();
    private readonly Dictionary<EquipmentSlot, ItemId> _equipment = new();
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

    public uint GetSkillLevel(SkillId skillId) => SkillProgression.GetLevelForExperience(GetSkillExperience(skillId));

    public ItemId GetEquippedTool(ToolSlot slot) => _toolBelt[slot];

    public ItemId? GetEquippedItem(EquipmentSlot slot) =>
        _equipment.TryGetValue(slot, out var itemId) ? itemId : null;

    public bool OwnsItem(ItemId itemId) =>
        Inventory.Contains(itemId, 1) || _equipment.ContainsValue(itemId) || _toolBelt.ContainsValue(itemId);

    internal bool TryEquip(ItemId itemId, EquipmentSlot slot)
    {
        if (!Items.ById.TryGetValue(itemId, out var item) || item.EquipmentSlot != slot)
            return false;

        var transferred = _equipment.TryGetValue(slot, out var previous)
            ? Inventory.TryReplaceEquipment(itemId, previous)
            : Inventory.TryRemove(itemId, 1);
        if (!transferred)
            return false;

        _equipment[slot] = itemId;
        return true;
    }

    internal bool TryUnequip(EquipmentSlot slot, int destinationIndex, int availableSlotCount)
    {
        if (destinationIndex < 0 || destinationIndex >= availableSlotCount
            || !_equipment.TryGetValue(slot, out var itemId))
            return false;

        if (destinationIndex < Inventory.Slots.Count && Inventory.Slots[destinationIndex] is ItemStack stack)
            return TryEquip(stack.ItemId, slot);

        if (!Inventory.TryInsertEquipment(destinationIndex, itemId))
            return false;

        _equipment.Remove(slot);
        return true;
    }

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

    internal void ApplySkillRewards(SkillId skillId, long experience, ItemStack? reward = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(experience);

        var skillExperience = checked(GetSkillExperience(skillId) + experience);
        var totalExperience = checked(TotalExperience + experience);

        if (reward is { } stack)
            Inventory.Add(stack.ItemId, stack.Quantity);
        _skillExperience[skillId] = skillExperience;
        TotalExperience = totalExperience;
    }
}
