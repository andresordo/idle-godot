using System.Collections.Immutable;

namespace Idle.Simulation.Content;

public static class GameContent
{
    private static readonly ImmutableArray<TradeOffer> FishermanOffers =
    [
        new(Items.FishermanHat.Id, "Hat", Items.RawShrimp.Id, 25),
        new(Items.FishermanShirt.Id, "Shirt", Items.RawSardine.Id, 25),
        new(Items.FishermanTrousers.Id, "Trousers", Items.RawTrout.Id, 15)
    ];

    public static ImmutableArray<TradeOffer> GetOffers(MerchantId merchant) =>
        merchant == MerchantId.Fisherman ? FishermanOffers : [];

    public static SkillDefinition GetSkill(SkillId id) => Skills.ById[id];

    public static ItemDefinition GetItem(ItemId id) => Items.ById[id];

    public static SkillActionDefinition GetSkillAction(SkillActionId id) => SkillActions.ById[id];

    public static CombatActionDefinition GetCombatAction(CombatActionId id) => CombatActions.ById[id];
}
