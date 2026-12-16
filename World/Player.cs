using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class Player : Node2D
{
	public Humanoid Humanoid { get; private set; }

	public override void _Ready()
	{
		Humanoid = GetNode<Humanoid>("Humanoid");
	}

	public void Face(float globalX)
	{
		var direction = globalX < GlobalPosition.X ? Vector2.Left : Vector2.Right;
		Transform = new Transform2D(direction, Vector2.Down, Position);
	}

	public void PlayWalk() => Humanoid.Play("Walk");

	public void PlayIdle() => Humanoid.Play("Idle");

	public void PlayActivity(PlayerState player)
	{
		if (player.Activity is Activity.Skilling skilling
			&& GameContent.GetSkillAction(skilling.ActionId).SkillId == Skills.Woodcutting.Id)
		{
			Humanoid.Play("Chop", showTool: player.GetEquippedTool(ToolSlot.Axe) == Items.BronzeAxe.Id);
			return;
		}

		PlayIdle();
	}
}
