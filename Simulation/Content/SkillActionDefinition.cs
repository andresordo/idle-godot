using System;

namespace Idle.Simulation.Content;

public sealed record SkillActionDefinition(
    SkillActionId Id,
    string Name,
    SkillId SkillId,
    uint RequiredLevel,
    TimeSpan Duration,
    ItemId RewardItemId,
    uint RewardQuantity,
    uint Experience);
