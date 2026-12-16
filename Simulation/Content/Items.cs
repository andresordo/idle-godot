using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Idle.Simulation.Content;

public static class Items
{
    public static readonly ItemDefinition Log;
    public static readonly ItemDefinition BronzeAxe;

    internal static readonly FrozenDictionary<ItemId, ItemDefinition> ById;

    static Items()
    {
        var items = new Dictionary<ItemId, ItemDefinition>();

        Log = Define(new ItemId(1), "log");
        BronzeAxe = Define(new ItemId(2), "Bronze Axe");

        ById = items.ToFrozenDictionary();

        ItemDefinition Define(ItemId id, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException($"Item {id} must have a name.");

            var item = new ItemDefinition(id, name);
            if (!items.TryAdd(id, item))
                throw new InvalidOperationException($"Duplicate item ID {id}.");

            return item;
        }
    }
}
