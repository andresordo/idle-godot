using Godot;
using Idle.Simulation.State;

public partial class Bee : Node3D
{
	private const float WingBeatsPerSecond = 7f;
	private Node3D _leftWing;
	private Node3D _rightWing;
	private float _wingPhase;

	public BeeState State { get; set; }

	public Vector3 PickCenter => Position + Vector3.Up * 0.44f;

	public override void _Ready()
	{
		_leftWing = GetNode<Node3D>("Model/Bee/Wing_L2");
		_rightWing = GetNode<Node3D>("Model/Bee/Wing_R2");
		_wingPhase = GD.Randf() * Mathf.Tau;
		ApplyFlight();
	}

	public override void _Process(double delta)
	{
		ApplyFlight();
		_wingPhase = (_wingPhase + Mathf.Tau * WingBeatsPerSecond * (float)delta) % Mathf.Tau;
		var angle = Mathf.DegToRad(32 + 26 * Mathf.Sin(_wingPhase));
		_leftWing.Rotation = new Vector3(0, 0, angle);
		_rightWing.Rotation = new Vector3(0, 0, -angle);
	}

	private void ApplyFlight()
	{
		Position = new Vector3(State.Position.X, State.Position.Y, State.Position.Z);
		Rotation = new Vector3(0, State.Heading, 0);
	}
}
