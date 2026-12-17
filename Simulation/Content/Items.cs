using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Idle.Simulation.Content;

public static class Items
{
    public static readonly ItemDefinition Log;
    public static readonly ItemDefinition BronzeAxe;
    public static readonly ItemDefinition RawShrimp;
    public static readonly ItemDefinition RawSardine;
    public static readonly ItemDefinition RawTrout;
    public static readonly ItemDefinition FishermanHat;
    public static readonly ItemDefinition FishermanShirt;
    public static readonly ItemDefinition FishermanTrousers;

    internal static readonly FrozenDictionary<ItemId, ItemDefinition> ById;

    static Items()
    {
        var items = new Dictionary<ItemId, ItemDefinition>();

        Log = Define(new ItemId(1), "Log");
        BronzeAxe = Define(new ItemId(2), "Bronze Axe");
        RawShrimp = Define(new ItemId(3), "Raw Shrimp");
        RawSardine = Define(new ItemId(4), "Raw Sardine");
        RawTrout = Define(new ItemId(5), "Raw Trout");
        FishermanHat = Define(new ItemId(6), "Fisherman's Hat", EquipmentSlot.Head);
        FishermanShirt = Define(new ItemId(7), "Fisherman's Shirt", EquipmentSlot.Chest);
        FishermanTrousers = Define(new ItemId(8), "Fisherman's Trousers", EquipmentSlot.Legs);

        ById = items.ToFrozenDictionary();

        ItemDefinition Define(ItemId id, string name, EquipmentSlot? equipmentSlot = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException($"Item {id} must have a name.");

            var item = new ItemDefinition(id, name, equipmentSlot);
            if (!items.TryAdd(id, item))
                throw new InvalidOperationException($"Duplicate item ID {id}.");

            return item;
        }
    }
}
