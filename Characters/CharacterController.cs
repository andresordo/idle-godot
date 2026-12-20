using System;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class CharacterController : Node3D
{
	private const float RunSpeed = 5.5f;

	private CharacterAnimator _character;
	private CombatTargetState _combatTarget;

	public event Action ActivityStopRequested;
	public event Action DoorwayClicked;
	public event Action<SkillActionId> SkillReached;
	public event Action<CombatActionId, CombatTargetState, System.Numerics.Vector3> CombatTargetReached;

	[Export] public Island Terrain { get; private set; }
	public Island.Destination? Destination { get; private set; }

	public override void _Ready()
	{
		_character = GetNode<CharacterAnimator>("Character");
	}

	public void TravelTo(Island terrain)
	{
		ActivityStopRequested?.Invoke();
		StopMoving();
		Terrain.SetActive(false);
		Terrain = terrain;
		Terrain.SetActive(true);
		Position = terrain.Doorway.ArrivalPosition;
		Face(Vector2.One);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
			return;

		var camera = GetViewport().GetCamera3D();
		var origin = camera.ProjectRayOrigin(click.Position);
		var direction = camera.ProjectRayNormal(click.Position);
		var hit = Terrain.Pick(origin, origin + direction * camera.Far);
		if (hit.Target is BearCave)
		{
			GetViewport().SetInputAsHandled();
			DoorwayClicked?.Invoke();
			return;
		}
		if (hit.Target is Bear bear)
		{
			GetViewport().SetInputAsHandled();
			bear.RearUp();
			return;
		}
		if (hit.Target is Bee bee)
		{
			GetViewport().SetInputAsHandled();
			if (bee.State.IsEngaged || bee.State == _combatTarget)
				return;

			ActivityStopRequested?.Invoke();
			Destination = null;
			_combatTarget = bee.State;
			return;
		}
		if (hit.Cell is not { } cell)
			return;

		GetViewport().SetInputAsHandled();
		var current = new Vector2(Position.X, Position.Z);
		if (Terrain.FindDestination(current, cell) is not { } destination)
			return;

		_combatTarget = null;
		var offset = new Vector2(destination.Position.X, destination.Position.Z) - current;
		if (destination.Action is null || offset != Vector2.Zero)
			ActivityStopRequested?.Invoke();

		if (offset == Vector2.Zero)
		{
			Arrive(destination);
			return;
		}

		Destination = destination;
		Face(offset);
		_character.Movement = CharacterAnimator.Locomotion.Run;
	}

	public override void _Process(double delta)
	{
		var current = new Vector2(Position.X, Position.Z);
		if (_combatTarget is { } opponent)
		{
			var action = CombatActions.Punch;
			var position = opponent.Position;
			var targetPosition = new Vector2(position.X, position.Z);
			var playerPosition = new System.Numerics.Vector3(Position.X, Position.Y, Position.Z);
			Face(targetPosition - current);
			if (action.IsInRange(playerPosition, position))
			{
				StopMoving();
				CombatTargetReached?.Invoke(action.Id, opponent, playerPosition);
				return;
			}

			_character.Movement = CharacterAnimator.Locomotion.Run;
			MoveToward(current, targetPosition, delta);
			return;
		}

		if (Destination is not { } destination)
			return;

		var target = new Vector2(destination.Position.X, destination.Position.Z);
		if (MoveToward(current, target, delta))
			Arrive(destination);
	}

	private bool MoveToward(Vector2 current, Vector2 target, double delta)
	{
		var next = current.MoveToward(target, RunSpeed * (float)delta);
		if (Terrain.GetReachableHeight(current, next) is not { } height)
		{
			StopMoving();
			return false;
		}

		Position = new Vector3(next.X, height, next.Y);
		return next == target;
	}

	private void Face(Vector2 offset)
	{
		_character.Rotation = new Vector3(0, Mathf.Atan2(offset.X, offset.Y), 0);
	}

	private void Arrive(Island.Destination destination)
	{
		StopMoving();
		if (destination.Action is { } action)
		{
			Face(destination.Target - new Vector2(Position.X, Position.Z));
			SkillReached?.Invoke(action);
		}
	}

	private void StopMoving()
	{
		Destination = null;
		_combatTarget = null;
		_character.Movement = CharacterAnimator.Locomotion.Idle;
	}
}
