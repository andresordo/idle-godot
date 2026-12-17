using System;
using Godot;

public partial class Humanoid : Node2D
{
	[Export] public HumanoidAppearance Appearance { get; private set; }
	[Export] private float PlaybackSpeed { get; set; } = 1f;
	[Export] private double IdleOffsetSeconds { get; set; }

	private AnimationPlayer _animation;
	private Sprite2D _heldTool;
	private Sprite2D _helmet;
	private string _targetAnimation;

	public override void _Ready()
	{
		_heldTool = GetNode<Sprite2D>("RightHand/HeldTool");

		var beard = GetNode<Sprite2D>("Head/Beard");
		beard.Texture = Appearance.Beard;
		beard.Offset = Appearance.BeardOffset;
		_helmet = GetNode<Sprite2D>("Head/Helmet");
		EquipHelmet(Appearance.Helmet, Appearance.HelmetOffset);

		_animation = GetNode<AnimationPlayer>("AnimationPlayer");
		_animation.SpeedScale = PlaybackSpeed;
		_animation.AnimationChanged += (_, _) => _heldTool.Visible = _heldTool.Texture != null;
		Play("Idle");
		if (IdleOffsetSeconds != 0)
			_animation.Seek(Mathf.PosMod(IdleOffsetSeconds, _animation.CurrentAnimationLength), true);
	}

	public void Play(string animation, Texture2D tool = null, Vector2I toolOffset = default,
		bool behindHand = false, string intro = null)
	{
		if (_targetAnimation != animation)
		{
			ValidateAnimation(animation);
			if (intro != null)
				ValidateAnimation(intro);

			_animation.Play(intro ?? animation);
			if (intro != null)
				_animation.Queue(animation);
			_animation.Advance(0);
			_targetAnimation = animation;
		}
		else if (_heldTool.Texture == tool && _heldTool.Offset == toolOffset && _heldTool.ShowBehindParent == behindHand)
		{
			return;
		}

		_heldTool.Texture = tool;
		_heldTool.Offset = toolOffset;
		_heldTool.ShowBehindParent = behindHand;
		_heldTool.Visible = tool != null && _animation.CurrentAnimation == animation;
	}

	private void ValidateAnimation(string animation)
	{
		if (!_animation.HasAnimation(animation))
			throw new ArgumentException($"Unknown humanoid animation '{animation}'.", nameof(animation));
		var clip = _animation.GetAnimation(animation);
		foreach (var pose in clip.GetMeta("poses").AsStringArray())
		{
			if (!Appearance.Regions.ContainsKey(pose))
				throw new InvalidOperationException($"{Appearance.ResourcePath} needs pose '{pose}' to play '{animation}'.");
		}
	}

	public void EquipHelmet(Texture2D texture, Vector2I offset = default)
	{
		_helmet.Texture = texture;
		_helmet.Offset = offset;
	}

	public void UnequipHelmet() => EquipHelmet(null);

	public void EquipChest(HumanoidAppearance appearance) =>
		GetNode<HumanoidPart>("Body").SetAppearance(appearance);

	public void EquipLegs(HumanoidAppearance appearance)
	{
		GetNode<HumanoidPart>("LeftLeg").SetAppearance(appearance);
		GetNode<HumanoidPart>("RightLeg").SetAppearance(appearance);
	}
}
