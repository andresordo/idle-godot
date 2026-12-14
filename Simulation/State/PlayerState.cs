using System;
using System.Collections.Generic;
using System.Linq;

namespace Idle.Simulation.State;

public sealed class PlayerState
{
    private readonly Dictionary<SkillId, long> _skillExperience = new();

    internal PlayerState() { }

    public Activity Activity { get; internal set; } = Activity.Idle;

    public TimeSpan SkillActionProgress { get; internal set; }

    public long TotalExperience => _skillExperience.Values.Sum();

    public long GetSkillExperience(SkillId skillId) => _skillExperience.GetValueOrDefault(skillId);

    internal void AddSkillExperience(SkillId skillId, long amount)
    {
        _skillExperience[skillId] = checked(GetSkillExperience(skillId) + amount);
    }
}
