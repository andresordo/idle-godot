using System;
using System.Numerics;

namespace Idle.Simulation.Content;

public sealed record CombatActionDefinition(
    CombatActionId Id,
    SkillId SkillId,
    TimeSpan Duration,
    uint Experience,
    float EngagementRange,
    float Reach)
{
    public bool IsInRange(Vector3 playerPosition, Vector3 targetPosition)
    {
        var offset = targetPosition - playerPosition;
        return offset.X * offset.X + offset.Z * offset.Z <= EngagementRange * EngagementRange;
    }
}
