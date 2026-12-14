using System.Collections.Frozen;

namespace Idle.Simulation.Content;

public static class GameContent
{
    private static readonly FrozenDictionary<SkillId, SkillDefinition> SkillsById =
        new[] { Skills.Woodcutting }.ToFrozenDictionary(skill => skill.Id);

    private static readonly FrozenDictionary<ItemId, ItemDefinition> ItemsById =
        new[] { Items.NormalLog }.ToFrozenDictionary(item => item.Id);

    private static readonly FrozenDictionary<SkillActionId, SkillActionDefinition> SkillActionsById =
        new[] { SkillActions.ChopNormalTree }.ToFrozenDictionary(action => action.Id);

    public static SkillDefinition GetSkill(SkillId id) => SkillsById[id];

    public static ItemDefinition GetItem(ItemId id) => ItemsById[id];

    public static SkillActionDefinition GetSkillAction(SkillActionId id) => SkillActionsById[id];
}
