using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Idle.Simulation.Content;

public static class SkillActions
{
    public static readonly SkillActionDefinition ChopNormalTree;

    internal static readonly FrozenDictionary<SkillActionId, SkillActionDefinition> ById;

    static SkillActions()
    {
        var actions = new Dictionary<SkillActionId, SkillActionDefinition>();

        ChopNormalTree = Define(new SkillActionDefinition(
            new SkillActionId(1),
            "Chop Normal Tree",
            UnitName: "chop",
            SkillId: Skills.Woodcutting.Id,
            RequiredLevel: 1,
            Duration: TimeSpan.FromSeconds(3),
            RewardItemId: Items.Log.Id,
            RewardQuantity: 1,
            Experience: 10));

        ById = actions.ToFrozenDictionary();

        SkillActionDefinition Define(SkillActionDefinition action)
        {
            if (string.IsNullOrWhiteSpace(action.Name) || string.IsNullOrWhiteSpace(action.UnitName))
                throw new InvalidOperationException($"Skill action {action.Id} must have a name and a unit name.");

            if (!Skills.ById.ContainsKey(action.SkillId))
                throw new InvalidOperationException($"Skill action {action.Id} references unknown skill {action.SkillId}.");

            if (action.Duration <= TimeSpan.Zero)
                throw new InvalidOperationException($"Skill action {action.Id} must have a positive duration.");

            if (!Items.ById.ContainsKey(action.RewardItemId))
                throw new InvalidOperationException($"Skill action {action.Id} references unknown reward item {action.RewardItemId}.");

            if (action.RewardQuantity == 0)
                throw new InvalidOperationException($"Skill action {action.Id} must have a positive reward quantity.");

            if (!actions.TryAdd(action.Id, action))
                throw new InvalidOperationException($"Duplicate skill action ID {action.Id}.");

            return action;
        }
    }
}
