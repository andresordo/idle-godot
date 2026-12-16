using System;
using System.Collections.Generic;

namespace Idle.Simulation.State;

public sealed class InventoryState
{
    private readonly Dictionary<ItemId, long> _stacks = new();

    internal InventoryState()
    {
        Stacks = _stacks.AsReadOnly();
    }

    public IReadOnlyDictionary<ItemId, long> Stacks { get; }

    public long Revision { get; private set; }

    public long GetQuantity(ItemId itemId) => _stacks.GetValueOrDefault(itemId);

    public bool Contains(ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        return GetQuantity(itemId) >= quantity;
    }

    internal void Add(ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var revision = checked(Revision + 1);
        _stacks[itemId] = checked(GetQuantity(itemId) + quantity);
        Revision = revision;
    }

    internal bool TryRemove(ItemId itemId, long quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var current = GetQuantity(itemId);
        if (current < quantity)
            return false;

        var revision = checked(Revision + 1);
        if (current == quantity)
            _stacks.Remove(itemId);
        else
            _stacks[itemId] = current - quantity;

        Revision = revision;
        return true;
    }
}
