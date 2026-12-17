using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Idle.Simulation.Content;

public static class SkillActions
{
    public static readonly SkillActionDefinition ChopNormalTree;
    public static readonly SkillActionDefinition FishPond;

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
            Rewards: [new(Items.Log.Id, Quantity: 1, Weight: 100)],
            Experience: 10));

        FishPond = Define(new SkillActionDefinition(
            new SkillActionId(2),
            "Fishing Pond",
            UnitName: "catch",
            SkillId: Skills.Fishing.Id,
            RequiredLevel: 1,
            Duration: TimeSpan.FromSeconds(5),
            Rewards:
            [
                new(Items.RawShrimp.Id, Quantity: 1, Weight: 60),
                new(Items.RawSardine.Id, Quantity: 1, Weight: 30),
                new(Items.RawTrout.Id, Quantity: 1, Weight: 10)
            ],
            Experience: 10));

        ById = actions.ToFrozenDictionary();

        SkillActionDefinition Define(SkillActionDefinition action)
        {
            if (string.IsNullOrWhiteSpace(action.Name) || string.IsNullOrWhiteSpace(action.UnitName))
                throw new InvalidOperationException($"Skill action {action.Id} must have a name and a unit name.");

            if (!Skills.ById.ContainsKey(action.SkillId))
                throw new InvalidOperationException($"Skill action {action.Id} references unknown skill {action.SkillId}.");

            if (action.RequiredLevel is 0 or > SkillProgression.MaxLevel)
                throw new InvalidOperationException($"Skill action {action.Id} requires an invalid level {action.RequiredLevel}.");

            if (action.Duration <= TimeSpan.Zero)
                throw new InvalidOperationException($"Skill action {action.Id} must have a positive duration.");

            if (action.Rewards.IsDefaultOrEmpty)
                throw new InvalidOperationException($"Skill action {action.Id} must have at least one reward.");

            foreach (var reward in action.Rewards)
            {
                if (!Items.ById.ContainsKey(reward.ItemId))
                    throw new InvalidOperationException($"Skill action {action.Id} references unknown reward item {reward.ItemId}.");

                if (reward.Quantity == 0 || reward.Weight == 0)
                    throw new InvalidOperationException($"Skill action {action.Id} requires positive reward quantities and weights.");
            }

            if (!actions.TryAdd(action.Id, action))
                throw new InvalidOperationException($"Duplicate skill action ID {action.Id}.");

            return action;
        }
    }
}
