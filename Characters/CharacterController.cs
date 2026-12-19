using Godot;

public partial class CharacterController : Node3D
{
	private const float RunSpeed = 5.5f;

	private Island _island;
	private CharacterAnimator _character;
	private Vector2? _destination;

	public Vector3? GlobalDestination =>
		_destination is { } target && _island.GetSurfaceHeight(target) is { } height
			? _island.ToGlobal(new Vector3(target.X, height, target.Y))
			: null;

	public override void _Ready()
	{
		_island = GetParent<Island>();
		_character = GetNode<CharacterAnimator>("Character");
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
			return;

		var camera = GetViewport().GetCamera3D();
		var origin = camera.ProjectRayOrigin(click.Position);
		var direction = camera.ProjectRayNormal(click.Position);
		if (_island.PickBlock(origin, direction) is not { } block)
			return;

		GetViewport().SetInputAsHandled();
		_destination = block;
		var offset = block - new Vector2(Position.X, Position.Z);
		if (offset == Vector2.Zero)
			return;

		_character.Rotation = new Vector3(0, Mathf.Atan2(offset.X, offset.Y), 0);
		_character.Movement = CharacterAnimator.Locomotion.Run;
	}

	public override void _Process(double delta)
	{
		if (_destination is not { } destination)
			return;

		var current = new Vector2(Position.X, Position.Z);
		var next = current.MoveToward(destination, RunSpeed * (float)delta);
		Position = new Vector3(next.X, _island.GetSurfaceHeight(next) ?? Position.Y, next.Y);

		if (next != destination)
			return;

		_destination = null;
		_character.Movement = CharacterAnimator.Locomotion.Idle;
	}
}
