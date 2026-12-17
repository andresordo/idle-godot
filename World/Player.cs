using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class Player : Node2D
{
	[Export] private HumanoidAppearance FishermanAppearance { get; set; }
	[Export] private Texture2D AxeTexture { get; set; }
	[Export] private Vector2I AxeOffset { get; set; }
	[Export] private Texture2D FishingRodTexture { get; set; }
	[Export] private Vector2I FishingRodOffset { get; set; }

	private Node2D _levelUp;
	private AnimationPlayer _levelUpAnimation;
	private (ItemId? Head, ItemId? Chest, ItemId? Legs) _displayedEquipment;

	public Humanoid Humanoid { get; private set; }

	public override void _Ready()
	{
		Humanoid = GetNode<Humanoid>("Humanoid");
		_levelUp = GetNode<Node2D>("LevelUp");
		_levelUpAnimation = _levelUp.GetNode<AnimationPlayer>("AnimationPlayer");
		_levelUpAnimation.AnimationFinished += _ => _levelUp.Hide();
	}

	public void Face(float globalX)
	{
		var direction = globalX < GlobalPosition.X ? Vector2.Left : Vector2.Right;
		Transform = new Transform2D(direction, Vector2.Down, Position);
		_levelUp.Transform = new Transform2D(direction, Vector2.Down, Vector2.Zero);
	}

	public void ShowLevelUp()
	{
		_levelUp.Show();
		_levelUpAnimation.Stop();
		_levelUpAnimation.Play("LevelUp");
	}

	public void PlayWalk() => Humanoid.Play("Walk");

	public void PlayIdle() => Humanoid.Play("Idle");

	public void RefreshEquipment(PlayerState player)
	{
		var head = player.GetEquippedItem(EquipmentSlot.Head);
		var chest = player.GetEquippedItem(EquipmentSlot.Chest);
		var legs = player.GetEquippedItem(EquipmentSlot.Legs);
		if (_displayedEquipment == (head, chest, legs))
			return;

		var headwear = head == Items.FishermanHat.Id ? FishermanAppearance : Humanoid.Appearance;
		Humanoid.EquipHelmet(headwear.Helmet, headwear.HelmetOffset);
		Humanoid.EquipChest(chest == Items.FishermanShirt.Id ? FishermanAppearance : Humanoid.Appearance);
		Humanoid.EquipLegs(legs == Items.FishermanTrousers.Id ? FishermanAppearance : Humanoid.Appearance);
		_displayedEquipment = (head, chest, legs);
	}

	public void PlayActivity(PlayerState player)
	{
		if (player.Activity is Activity.Skilling skilling)
		{
			var skill = GameContent.GetSkillAction(skilling.ActionId).SkillId;
			if (skill == Skills.Woodcutting.Id)
			{
				var axe = player.GetEquippedTool(ToolSlot.Axe) == Items.BronzeAxe.Id ? AxeTexture : null;
				Humanoid.Play("Chop", axe, AxeOffset);
				return;
			}

			if (skill == Skills.Fishing.Id)
			{
				Humanoid.Play("Fish", FishingRodTexture, FishingRodOffset, behindHand: true, intro: "FishStart");
				return;
			}
		}

		PlayIdle();
	}
}
