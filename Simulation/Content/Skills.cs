using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace Idle.Simulation.Content;

public static class Skills
{
    public static readonly SkillDefinition Woodcutting;

    internal static readonly FrozenDictionary<SkillId, SkillDefinition> ById;

    static Skills()
    {
        var skills = new Dictionary<SkillId, SkillDefinition>();

        Woodcutting = Define(new SkillId(1), "Woodcutting");

        ById = skills.ToFrozenDictionary();

        SkillDefinition Define(SkillId id, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException($"Skill {id} must have a name.");

            var skill = new SkillDefinition(id, name);
            if (!skills.TryAdd(id, skill))
                throw new InvalidOperationException($"Duplicate skill ID {id}.");

            return skill;
        }
    }
}
