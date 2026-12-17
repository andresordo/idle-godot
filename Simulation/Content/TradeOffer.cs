namespace Idle.Simulation.Content;

public sealed record TradeOffer(ItemId ItemId, string ShortName, ItemId CostItemId, long CostQuantity);
