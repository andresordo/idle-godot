#if DEBUG && TOOLS
using System;
using Godot;
using Idle.Simulation.State;

public partial class Main
{
	private int _skillSpeed = 1;

	partial void AdjustSkillTime(ref TimeSpan elapsed)
	{
		if (_simulation.Player.Activity is Activity.Skilling)
			elapsed *= _skillSpeed;
	}

	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
			return;

		switch (key.GetKeycodeWithModifiers())
		{
			case Key.F6:
				AdvanceSimulation();
				_skillSpeed = _skillSpeed switch
				{
					1 => 10,
					10 => 100,
					_ => 1
				};
				GD.Print($"Skill speed: {_skillSpeed}×");
				break;
			case Key.F7 when _simulation.Player.Activity is Activity.Skilling:
				AdvanceSimulationBy(TimeSpan.FromMinutes(1));
				RefreshPresentation();
				break;
			default:
				return;
		}

		GetViewport().SetInputAsHandled();
	}
}
#endif
