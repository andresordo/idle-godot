using Godot;

public partial class CharacterController : Node3D
{
	private const float RunSpeed = 5.5f;

	private Island _island;
	private CharacterAnimator _character;
	private Vector3? _destination;

	public Vector3? GlobalDestination =>
		_destination is { } target ? _island.ToGlobal(target) : null;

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
		var current = new Vector2(Position.X, Position.Z);
		var target = new Vector2(block.X, block.Z);
		if (!_island.CanWalkTo(current, (Vector2I)target))
			return;

		var offset = target - current;
		if (offset == Vector2.Zero)
		{
			StopMoving();
			return;
		}

		_destination = block;
		_character.Rotation = new Vector3(0, Mathf.Atan2(offset.X, offset.Y), 0);
		_character.Movement = CharacterAnimator.Locomotion.Run;
	}

	public override void _Process(double delta)
	{
		if (_destination is not { } destination)
			return;

		var current = new Vector2(Position.X, Position.Z);
		var target = new Vector2(destination.X, destination.Z);
		var next = current.MoveToward(target, RunSpeed * (float)delta);
		if (_island.GetWalkableHeight((Vector2I)next.Round()) is not { } height)
		{
			StopMoving();
			return;
		}

		Position = new Vector3(next.X, height, next.Y);
		if (next == target)
			StopMoving();
	}

	private void StopMoving()
	{
		_destination = null;
		_character.Movement = CharacterAnimator.Locomotion.Idle;
	}
}
