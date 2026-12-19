using Godot;

public partial class FixedHeightCamera : Camera3D
{
	private float _height;

	public override void _Ready()
	{
		_height = GlobalPosition.Y;
	}

	public override void _Process(double delta)
	{
		var position = GlobalPosition;
		if (position.Y != _height)
			GlobalPosition = position with { Y = _height };
	}
}
