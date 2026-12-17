using System;
using System.Collections.Immutable;

namespace Idle.Simulation.Content;

public sealed record SkillActionDefinition(
    SkillActionId Id,
    string Name,
    string UnitName,
    SkillId SkillId,
    uint RequiredLevel,
    TimeSpan Duration,
    ImmutableArray<SkillActionReward> Rewards,
    uint Experience);
