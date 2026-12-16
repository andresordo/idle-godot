using System;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;
using Idle.UI;
using Stopwatch = System.Diagnostics.Stopwatch;

public partial class Main : CenterContainer
{
	private readonly GameSimulation _simulation = new();
	private readonly Stopwatch _clock = new();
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

		_world = GetNode<World>("WorldDisplay/World");
		_hud = GetNode<HUD>("HUD");
		_world.SkillReached += StartSkilling;
		_world.MovementStarted += StopActivity;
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

	private void AdvanceSimulation()
	{
		var now = _clock.Elapsed;
		var result = _simulation.Advance(now - _lastUpdate);
		_lastUpdate = now;
		if (result.SkillActionsCompleted > 0
			&& _simulation.Player.Activity is Activity.Skilling skilling
			&& skilling.ActionId == SkillActions.ChopNormalTree.Id)
			_world.ShowLogReward();
	}

	private void RefreshPresentation()
	{
		_world.Refresh(_simulation.Player);
		_hud.Refresh(_simulation.Player, _world.PreviewActionId);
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
