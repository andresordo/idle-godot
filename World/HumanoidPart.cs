using Godot;

public partial class HumanoidPart : Sprite2D
{
	private HumanoidAppearance _appearance;

	[Export]
	private string Pose
	{
		get;
		set
		{
			if (field == value)
				return;

			RegionRect = _appearance.Regions[value];
			field = value;
		}
	}

	public override void _Ready()
	{
		_appearance = GetParent<Humanoid>().Appearance;
		Texture = _appearance.Atlas;
	}
}
