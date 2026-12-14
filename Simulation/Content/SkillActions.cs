using System;

namespace Idle.Simulation.Content;

public static class SkillActions
{
    public static readonly SkillActionDefinition ChopNormalTree = new(
        new SkillActionId(1),
        "Chop Normal Tree",
        Skills.Woodcutting.Id,
        RequiredLevel: 1,
        Duration: TimeSpan.FromSeconds(3),
        RewardItemId: Items.NormalLog.Id,
        RewardQuantity: 1,
        Experience: 10);
}
