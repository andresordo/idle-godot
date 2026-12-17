using Godot;

public partial class Portal : Node2D
{
	[Export] private Rect2 InteractionArea { get; set; }
	[Export] public AreaId Destination { get; private set; }

	public bool ContainsPoint(Vector2 viewportPosition)
	{
		return IsVisibleInTree() && InteractionArea.HasPoint(MakeCanvasPositionLocal(viewportPosition));
	}
}
