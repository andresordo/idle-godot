using System;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;
using Stopwatch = System.Diagnostics.Stopwatch;

// TODO: Replace the hardcoded tree UI after the initial test of simulation timing. Do not use it as a template for other activities.
public partial class Main : CenterContainer
{
	private readonly GameSimulation _simulation = new();
	private readonly Stopwatch _clock = new();
	private Button _treeButton;
	private ProgressBar _treeProgress;
	private Label _totalExperience;
	private TimeSpan _lastUpdate;
	private bool _applicationPaused;

	private bool IsChoppingTree => _simulation.Player.Activity is Activity.Skilling skilling
		&& skilling.ActionId == SkillActions.ChopNormalTree.Id;

	public override void _Ready()
	{
		if (OS.HasFeature("pc"))
		{
			var window = GetWindow();
			window.MinSize = window.ContentScaleSize;
		}

		GetNode<Label>("%ExperiencePerChop").Text = $"+{SkillActions.ChopNormalTree.Experience:N0} XP per chop";
		_totalExperience = GetNode<Label>("%TotalExperience");
		UpdateTotalExperience();
		_treeProgress = GetNode<ProgressBar>("%TreeProgress");
		_treeProgress.MaxValue = SkillActions.ChopNormalTree.Duration.TotalSeconds;
		_treeButton = GetNode<Button>("%TreeButton");
		_treeButton.Pressed += ToggleChopping;
		UpdateClock();
	}

	public override void _Process(double delta)
	{
		AdvanceSimulation();
		UpdateTreeProgress();
	}

	private void ToggleChopping()
	{
		AdvanceSimulation();
		if (IsChoppingTree)
			_simulation.StopActivity();
		else
			_simulation.StartSkilling(SkillActions.ChopNormalTree.Id);

		_treeButton.Text = IsChoppingTree ? "Stop" : "Start";
		UpdateTreeProgress();
	}

	private void UpdateTreeProgress()
	{
		_treeProgress.Value = IsChoppingTree ? _simulation.Player.SkillActionProgress.TotalSeconds : 0;
	}

	private void UpdateTotalExperience()
	{
		_totalExperience.Text = $"Total XP: {_simulation.Player.TotalExperience:N0}";
	}

	private void AdvanceSimulation()
	{
		var now = _clock.Elapsed;
		var result = _simulation.Advance(now - _lastUpdate);
		_lastUpdate = now;

		if (result.SkillActionsCompleted > 0)
			UpdateTotalExperience();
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
