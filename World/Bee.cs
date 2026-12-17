using System;
using Godot;

public partial class Bee : Node2D
{
	private const double RoundTripSeconds = 9;
	private const double BobSeconds = 1.35;
	private const float FlightRadius = 96;
	private const float ArcHeight = 36;
	private const float BobHeight = 5;

	private Sprite2D _sprite;
	private double _elapsed;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite2D>("Sprite2D");
	}

	public override void _Process(double delta)
	{
		_elapsed += delta;
		var phase = Math.Tau * _elapsed / RoundTripSeconds;
		var offset = (float)Math.Sin(phase);
		var bob = BobHeight * (float)Math.Sin(Math.Tau * _elapsed / BobSeconds);
		_sprite.Position = new Vector2(FlightRadius * offset, ArcHeight * offset * offset + bob).Round();
		_sprite.FlipH = Math.Cos(phase) > 0;
	}
}
