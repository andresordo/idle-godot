namespace Idle.Simulation.Content;

public sealed record ItemDefinition(ItemId Id, string Name, EquipmentSlot? EquipmentSlot = null);
