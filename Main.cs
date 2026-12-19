using System;
using Godot;
using Idle.Simulation;

public partial class Main : Node3D
{
	private readonly GameSimulation _simulation = new();

	public override void _Process(double delta)
	{
		_simulation.Advance(TimeSpan.FromSeconds(delta));
	}
}
