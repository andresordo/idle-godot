using System;
using System.Collections.Generic;

namespace Idle.Simulation.State;

public sealed class InventoryState
{
    private readonly List<ItemStack?> _slots = new();
    private readonly Dictionary<ItemId, int> _slotByItem = new();

    internal InventoryState()
    {
        Slots = _slots.AsReadOnly();
    }

    public IReadOnlyList<ItemStack?> Slots { get; }

    public long Revision { get; private set; }

    public long GetQuantity(ItemId itemId) =>
        _slotByItem.TryGetValue(itemId, out var index) ? GetStack(index).Quantity : 0;

    public bool Contains(ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        return GetQuantity(itemId) >= quantity;
    }

    internal void Add(ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var revision = checked(Revision + 1);
        if (_slotByItem.TryGetValue(itemId, out var index))
        {
            var stack = GetStack(index);
            _slots[index] = stack with { Quantity = checked(stack.Quantity + quantity) };
        }
        else
        {
            index = _slotByItem.Count == _slots.Count ? _slots.Count : _slots.IndexOf(null);
            Insert(index, new ItemStack(itemId, quantity));
        }

        Revision = revision;
    }

    private void Insert(int index, ItemStack stack)
    {
        EnsureSlot(index);
        _slots[index] = stack;
        _slotByItem.Add(stack.ItemId, index);
    }

    internal bool TryInsertEquipment(int index, ItemId itemId)
    {
        if (_slotByItem.ContainsKey(itemId) || (index < _slots.Count && _slots[index].HasValue))
            return false;

        var revision = checked(Revision + 1);
        Insert(index, new ItemStack(itemId, 1));
        Revision = revision;
        return true;
    }

    internal bool TryReplaceEquipment(ItemId itemId, ItemId replacement)
    {
        if (!_slotByItem.TryGetValue(itemId, out var index) || GetStack(index).Quantity != 1
            || _slotByItem.ContainsKey(replacement))
            return false;

        var revision = checked(Revision + 1);
        _slotByItem.Remove(itemId);
        Insert(index, new ItemStack(replacement, 1));
        Revision = revision;
        return true;
    }

    internal bool TryRemove(ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (!_slotByItem.TryGetValue(itemId, out var index))
            return false;

        var stack = GetStack(index);
        if (stack.Quantity < quantity)
            return false;

        var revision = checked(Revision + 1);
        if (stack.Quantity == quantity)
        {
            _slotByItem.Remove(itemId);
            _slots[index] = null;
            TrimEmptyTail();
        }
        else
            _slots[index] = stack with { Quantity = stack.Quantity - quantity };

        Revision = revision;
        return true;
    }

    internal bool TryMove(ItemId itemId, int destinationIndex, int availableSlotCount)
    {
        if (destinationIndex < 0 || destinationIndex >= availableSlotCount)
            return false;

        if (!_slotByItem.TryGetValue(itemId, out var sourceIndex) || sourceIndex == destinationIndex)
            return false;

        var revision = checked(Revision + 1);
        EnsureSlot(destinationIndex);

        var displaced = _slots[destinationIndex];
        _slots[destinationIndex] = _slots[sourceIndex];
        _slots[sourceIndex] = displaced;
        _slotByItem[itemId] = destinationIndex;
        if (displaced is ItemStack stack)
            _slotByItem[stack.ItemId] = sourceIndex;
        else
            TrimEmptyTail();

        Revision = revision;
        return true;
    }

    private void EnsureSlot(int index)
    {
        _slots.EnsureCapacity(index + 1);
        while (_slots.Count <= index)
            _slots.Add(null);
    }

    private ItemStack GetStack(int index) =>
        _slots[index] ?? throw new InvalidOperationException($"Expected a stack in slot {index}.");

    private void TrimEmptyTail()
    {
        while (_slots.Count > 0 && _slots[^1] is null)
            _slots.RemoveAt(_slots.Count - 1);
    }
}
