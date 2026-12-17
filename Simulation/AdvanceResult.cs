namespace Idle.Simulation;

public readonly record struct AdvanceResult(long SkillActionsCompleted, ItemId? LastRewardItemId, bool LeveledUp);
