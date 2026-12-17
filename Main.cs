using System;
using Godot;
using Idle.Simulation;
using Idle.UI;
using Stopwatch = System.Diagnostics.Stopwatch;

public partial class Main : CenterContainer
{
	private readonly GameSimulation _simulation = new();
	private readonly Stopwatch _clock = new();
	private SubViewportContainer _worldDisplay;
	private World _world;
	private HUD _hud;
	private TimeSpan _lastUpdate;
	private bool _applicationPaused;

	public override void _Ready()
	{
		if (OS.HasFeature("pc"))
		{
			var window = GetWindow();
			window.MinSize = window.ContentScaleSize;
		}

		_worldDisplay = GetNode<SubViewportContainer>("WorldDisplay");
		_world = _worldDisplay.GetNode<World>("World");
		_hud = GetNode<HUD>("HUD");
		_world.SkillReached += StartSkilling;
		_world.ActivityStopRequested += StopActivity;
		_hud.NpcMenuDismissed += _world.DismissNpcMenu;
		_hud.InventoryMoveRequested += MoveInventoryStack;
		_hud.EquipRequested += Equip;
		_hud.UnequipRequested += Unequip;
		_hud.PurchaseRequested += Purchase;
		RefreshPresentation();
		UpdateClock();
	}

	public override void _Process(double delta)
	{
		AdvanceSimulation();
		RefreshPresentation();
	}

	private void StartSkilling(SkillActionId actionId)
	{
		AdvanceSimulation();
		_simulation.StartSkilling(actionId);
		RefreshPresentation();
	}

	private void StopActivity()
	{
		AdvanceSimulation();
		_simulation.StopActivity();
		RefreshPresentation();
	}

	private void MoveInventoryStack(ItemId itemId, int destinationIndex, int availableSlotCount)
	{
		AdvanceSimulation();
		_simulation.TryMoveInventoryStack(itemId, destinationIndex, availableSlotCount);
		RefreshPresentation();
	}

	private void Equip(ItemId itemId, EquipmentSlot slot)
	{
		AdvanceSimulation();
		_simulation.TryEquip(itemId, slot);
		RefreshPresentation();
	}

	private void Unequip(EquipmentSlot slot, int destinationIndex, int availableSlotCount)
	{
		AdvanceSimulation();
		_simulation.TryUnequip(slot, destinationIndex, availableSlotCount);
		RefreshPresentation();
	}

	private void Purchase(ItemId itemId)
	{
		if (_world.CurrentInteraction is not { Text: null } interaction)
			return;

		AdvanceSimulation();
		_simulation.TryPurchase(interaction.Merchant, itemId);
		RefreshPresentation();
	}

	private void AdvanceSimulation()
	{
		var now = _clock.Elapsed;
		var elapsed = now - _lastUpdate;
		_lastUpdate = now;
		AdjustSkillTime(ref elapsed);
		AdvanceSimulationBy(elapsed);
	}

	partial void AdjustSkillTime(ref TimeSpan elapsed);

	private void AdvanceSimulationBy(TimeSpan elapsed)
	{
		var result = _simulation.Advance(elapsed);
		if (result.SkillActionsCompleted > 0)
		{
			var icon = result.LastRewardItemId is ItemId itemId ? ItemIcons.Get(itemId) : null;
			_world.ShowRewards(icon, result.LeveledUp);
		}
	}

	private void RefreshPresentation()
	{
		_world.Refresh(_simulation.Player);
		_hud.Refresh(_simulation.Player);
		if (_world.CurrentInteraction is { } interaction)
			_hud.ShowInteraction(_worldDisplay.GetGlobalTransformWithCanvas() * interaction.Position,
				interaction.Text, interaction.Merchant, _simulation.Player);
		else
			_hud.HideInteraction();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationPaused)
			_applicationPaused = true;
		else if (what == NotificationApplicationResumed)
			_applicationPaused = false;
		else if (what != NotificationPaused && what != NotificationUnpaused)
			return;

		UpdateClock();
	}

	private void UpdateClock()
	{
		if (CanProcess() && !_applicationPaused)
			_clock.Start();
		else
			_clock.Stop();
	}
}
