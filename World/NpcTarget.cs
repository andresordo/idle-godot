using Godot;
using Idle.Simulation;

public partial class NpcTarget : Node2D
{
	[Export] private Rect2 InteractionArea { get; set; }
	[Export] private string DialogueKey { get; set; }
	[Export] public MerchantId Merchant { get; private set; }
	[Export(PropertyHint.Range, "1,10,1,or_greater")] private int TalkRangeTiles { get; set; } = 3;

	public DialogueId? DialogueId => string.IsNullOrWhiteSpace(DialogueKey) ? null : new DialogueId(DialogueKey);

	public Vector2 SpeechPosition =>
		ToGlobal(new Vector2(InteractionArea.GetCenter().X, InteractionArea.Position.Y)) + Vector2.Up * 6;

	public bool ContainsPoint(Vector2 viewportPosition)
	{
		return IsVisibleInTree() && InteractionArea.HasPoint(MakeCanvasPositionLocal(viewportPosition));
	}

	public float GetApproachX(float playerX, int tileWidth)
	{
		var range = TalkRangeTiles * tileWidth;
		return Mathf.Clamp(playerX, GlobalPosition.X - range, GlobalPosition.X + range);
	}
}
