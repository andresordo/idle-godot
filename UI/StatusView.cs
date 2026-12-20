using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class StatusView : VBoxContainer
{
	private Label _activity;
	private Label _experience;
	private SkillId _displayedSkill = Skills.Woodcutting.Id;

	public override void _Ready()
	{
		_activity = GetNode<Label>("Activity/Value");
		_experience = GetNode<Label>("Experience/Value");
	}

	public void Refresh(PlayerState player)
	{
		switch (player.Activity)
		{
			case Activity.Combat combat:
				_displayedSkill = GameContent.GetCombatAction(combat.ActionId).SkillId;
				_activity.Text = "Combat";
				break;
			case Activity.Skilling skilling:
				_displayedSkill = GameContent.GetSkillAction(skilling.ActionId).SkillId;
				_activity.Text = GameContent.GetSkill(_displayedSkill).Name;
				break;
			default:
				_activity.Text = "None";
				break;
		}

		_experience.Text = player.GetSkillExperience(_displayedSkill).ToString("N0");
	}
}
