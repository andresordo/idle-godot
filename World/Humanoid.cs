using System;
using Godot;

public partial class Humanoid : Node2D
{
	[Export] public HumanoidAppearance Appearance { get; private set; }
	[Export] private float PlaybackSpeed { get; set; } = 1f;
	[Export] private double IdleOffsetSeconds { get; set; }
	[Export] private Texture2D HeldToolTexture { get; set; }
	[Export] private Vector2I HeldToolOffset { get; set; }

	private AnimationPlayer _animation;
	private Sprite2D _heldTool;
	private Sprite2D _helmet;
	private string _currentAnimation;

	public override void _Ready()
	{
		_heldTool = GetNode<Sprite2D>("RightHand/HeldTool");
		_heldTool.Texture = HeldToolTexture;
		_heldTool.Offset = HeldToolOffset;

		var beard = GetNode<Sprite2D>("Head/Beard");
		beard.Texture = Appearance.Beard;
		beard.Offset = Appearance.BeardOffset;
		_helmet = GetNode<Sprite2D>("Head/Helmet");
		EquipHelmet(Appearance.Helmet, Appearance.HelmetOffset);

		_animation = GetNode<AnimationPlayer>("AnimationPlayer");
		_animation.SpeedScale = PlaybackSpeed;
		Play("Idle");
		if (IdleOffsetSeconds != 0)
			_animation.Seek(Mathf.PosMod(IdleOffsetSeconds, _animation.CurrentAnimationLength), true);
	}

	public void Play(string animation, bool showTool = false)
	{
		if (_currentAnimation != animation)
		{
			if (!_animation.HasAnimation(animation))
				throw new ArgumentException($"Unknown humanoid animation '{animation}'.", nameof(animation));
			var clip = _animation.GetAnimation(animation);
			foreach (var pose in clip.GetMeta("poses").AsStringArray())
			{
				if (!Appearance.Regions.ContainsKey(pose))
					throw new InvalidOperationException($"{Appearance.ResourcePath} needs pose '{pose}' to play '{animation}'.");
			}

			_animation.Play(animation);
			_animation.Advance(0);
			_currentAnimation = animation;
		}

		if (_heldTool.Visible != showTool)
			_heldTool.Visible = showTool;
	}

	public void EquipHelmet(Texture2D texture, Vector2I offset = default)
	{
		_helmet.Texture = texture;
		_helmet.Offset = offset;
	}

	public void UnequipHelmet() => EquipHelmet(null);
}
