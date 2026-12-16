using Godot;

[Tool]
public partial class MenuBackdrop : NinePatchRect
{
	private const int PixelsPerBlock = 24;

	[Export]
	public Vector2I SizeInBlocks
	{
		get => (Vector2I)CustomMinimumSize / PixelsPerBlock;
		set
		{
			var size = (Vector2)value.Max(1) * PixelsPerBlock;
			CustomMinimumSize = size;
			CustomMaximumSize = size;
		}
	}
}
