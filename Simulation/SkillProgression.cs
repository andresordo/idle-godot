using System;

namespace Idle.Simulation;

public static class SkillProgression
{
    public const uint MaxLevel = 100;

    private const int BaseExperience = 300;
    private const double LevelsPerDoubling = 10;

    private static readonly long[] ExperienceThresholds = BuildExperienceThresholds();

    public static uint GetLevelForExperience(long experience)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(experience);

        var index = Array.BinarySearch(ExperienceThresholds, experience);
        return (uint)(index >= 0 ? index + 1 : ~index);
    }

    public static long GetExperienceForLevel(uint level)
    {
        ArgumentOutOfRangeException.ThrowIfZero(level);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);

        return ExperienceThresholds[level - 1];
    }

    private static long[] BuildExperienceThresholds()
    {
        var thresholds = new long[MaxLevel];
        for (var level = 1; level < thresholds.Length; level++)
        {
            var cost = BaseExperience * Math.Pow(2, (level - 1) / LevelsPerDoubling);
            thresholds[level] = checked(thresholds[level - 1] + (long)Math.Round(cost));
        }

        return thresholds;
    }
}
