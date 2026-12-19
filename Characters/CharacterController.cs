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
		if (@event is InputEventKey { Pressed: true, Echo: false } key)
		{
			PreviewAnimation(key.GetKeycodeWithModifiers());
			return;
		}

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

	private void PreviewAnimation(Key key)
	{
		switch (key)
		{
			case Key.Key1 or Key.Kp1:
				_character.PlayAction(CharacterAnimator.UpperBodyAction.Swing);
				break;
			case Key.Key2 or Key.Kp2:
				_character.PlayAction(CharacterAnimator.UpperBodyAction.SwingCombo);
				break;
			case Key.Key3 or Key.Kp3:
				if (_character.CurrentAction == CharacterAnimator.UpperBodyAction.Chop)
					_character.StopAction();
				else
					_character.PlayAction(CharacterAnimator.UpperBodyAction.Chop);
				break;
			case Key.Key4 or Key.Kp4:
				PreviewMovement(CharacterAnimator.Locomotion.Walk);
				break;
			case Key.Key5 or Key.Kp5:
				PreviewMovement(CharacterAnimator.Locomotion.Idle);
				break;
			case Key.Key6 or Key.Kp6:
				PreviewMovement(CharacterAnimator.Locomotion.Run);
				break;
			default:
				return;
		}

		GetViewport().SetInputAsHandled();
	}

	private void PreviewMovement(CharacterAnimator.Locomotion movement)
	{
		_destination = null;
		_character.StopAction();
		_character.Movement = movement;
	}

	private void StopMoving()
	{
		_destination = null;
		_character.Movement = CharacterAnimator.Locomotion.Idle;
	}
}
