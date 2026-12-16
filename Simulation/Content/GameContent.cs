namespace Idle.Simulation.Content;

public static class GameContent
{
    public static SkillDefinition GetSkill(SkillId id) => Skills.ById[id];

    public static ItemDefinition GetItem(ItemId id) => Items.ById[id];

    public static SkillActionDefinition GetSkillAction(SkillActionId id) => SkillActions.ById[id];
}
