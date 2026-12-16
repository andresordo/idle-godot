using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;

public partial class TreeTarget : Node2D
{
	[Export] private Rect2 InteractionArea { get; set; }
	[Export] private float ApproachDistance { get; set; }

	public SkillActionId ActionId => SkillActions.ChopNormalTree.Id;

	public bool ContainsPoint(Vector2 viewportPosition)
	{
		return IsVisibleInTree() && InteractionArea.HasPoint(MakeCanvasPositionLocal(viewportPosition));
	}

	public float GetApproachX(float playerX)
	{
		var treeX = GlobalPosition.X;
		return playerX <= treeX ? treeX - ApproachDistance : treeX + ApproachDistance;
	}
}
