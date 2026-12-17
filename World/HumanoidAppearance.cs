using Godot;
using Godot.Collections;

[GlobalClass]
public partial class HumanoidAppearance : Resource
{
	[Export] public Texture2D Atlas { get; private set; }
	[Export] public Dictionary<string, Rect2> Regions { get; private set; } = new();
	[Export] public Texture2D Beard { get; private set; }
	[Export] public Vector2I BeardOffset { get; private set; }
	[Export] public Texture2D Helmet { get; private set; }
	[Export] public Vector2I HelmetOffset { get; private set; }
}
