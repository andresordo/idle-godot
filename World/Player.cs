using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class Player : Node2D
{
	private AnimationPlayer _animation;
	private Sprite2D _heldTool;
	private string _currentAnimation;

	public override void _Ready()
	{
		_animation = GetNode<AnimationPlayer>("AnimationPlayer");
		_heldTool = GetNode<Sprite2D>("%HeldTool");
	}

	public void Face(float globalX)
	{
		var direction = globalX < GlobalPosition.X ? Vector2.Left : Vector2.Right;
		Transform = new Transform2D(direction, Vector2.Down, Position);
	}

	public void PlayWalk() => Play("Walk");

	public void PlayIdle() => Play("Idle");

	public void PlayActivity(PlayerState player)
	{
		if (player.Activity is Activity.Skilling skilling
			&& GameContent.GetSkillAction(skilling.ActionId).SkillId == Skills.Woodcutting.Id)
		{
			Play("Chop", player.GetEquippedTool(ToolSlot.Axe) == Items.BronzeAxe.Id);
			return;
		}

		PlayIdle();
	}

	private void Play(string animation, bool showTool = false)
	{
		if (_heldTool.Visible != showTool)
			_heldTool.Visible = showTool;
		if (_currentAnimation == animation)
			return;

		_currentAnimation = animation;
		_animation.Play(animation);
		_animation.Advance(0);
	}
}
