using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

namespace Idle.UI;

public partial class HUD : CanvasLayer
{
	private MenuBar _menuBar;
	private PanelContainer _activityPanel;
	private Label _skillName;
	private Label _rewardsPerAction;
	private ProgressBar _actionProgress;
	private Label _totals;
	private SkillActionId? _displayedActionId;
	private ItemDefinition _reward;
	private (long Experience, long Quantity)? _displayedTotals;

	public override void _Ready()
	{
		_menuBar = GetNode<MenuBar>("MenuBar");
		_activityPanel = GetNode<PanelContainer>("Activity");
		_skillName = GetNode<Label>("%SkillName");
		_rewardsPerAction = GetNode<Label>("%RewardsPerAction");
		_actionProgress = GetNode<ProgressBar>("%ActionProgress");
		_totals = GetNode<Label>("%Totals");
	}

	public void Refresh(PlayerState player, SkillActionId? previewActionId)
	{
		_menuBar.Refresh(player);

		var skilling = player.Activity as Activity.Skilling;
		var actionId = skilling?.ActionId ?? previewActionId;
		if (_displayedActionId != actionId || _displayedTotals is null)
		{
			ShowAction(actionId);
			_displayedActionId = actionId;
			_displayedTotals = null;
		}

		_actionProgress.Value = skilling is null ? 0 : player.SkillActionProgress.TotalSeconds;

		var quantity = _reward is null ? 0 : player.Inventory.GetQuantity(_reward.Id);
		if (_displayedTotals == (player.TotalExperience, quantity))
			return;

		_displayedTotals = (player.TotalExperience, quantity);
		var experience = $"Total XP: {player.TotalExperience:N0}";
		_totals.Text = _reward is null ? experience : $"{experience}\n{_reward.Name}: {quantity:N0}";
	}

	private void ShowAction(SkillActionId? actionId)
	{
		_activityPanel.Visible = actionId.HasValue;
		if (actionId is not SkillActionId id)
		{
			_reward = null;
			return;
		}

		var action = GameContent.GetSkillAction(id);
		_reward = GameContent.GetItem(action.RewardItemId);
		_skillName.Text = GameContent.GetSkill(action.SkillId).Name;
		_rewardsPerAction.Text = $"+{action.Experience:N0} XP · +{action.RewardQuantity:N0} {_reward.Name} per {action.UnitName}";
		_actionProgress.MaxValue = action.Duration.TotalSeconds;
	}
}
