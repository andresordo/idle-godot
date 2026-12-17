using System;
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

	public void SetAppearance(HumanoidAppearance appearance)
	{
		if (_appearance == appearance)
			return;

		var prefix = $"{Name}.";
		foreach (var pose in GetParent<Humanoid>().Appearance.Regions.Keys)
		{
			if (pose.StartsWith(prefix, StringComparison.Ordinal) && !appearance.Regions.ContainsKey(pose))
				throw new InvalidOperationException($"{appearance.ResourcePath} needs pose '{pose}' to replace {Name}.");
		}

		_appearance = appearance;
		Texture = appearance.Atlas;
		if (!string.IsNullOrEmpty(Pose))
			RegionRect = appearance.Regions[Pose];
	}
}
