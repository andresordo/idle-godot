using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Idle.Simulation;
using Idle.Simulation.State;

public partial class World : SubViewport
{
	private const float TilesPerSecond = 6.5f;

	[Export] private Texture2D LogTexture { get; set; }

	private readonly Dictionary<int, Vector2> _surfaceByColumn = new();
	private TileMapLayer _terrain;
	private Sprite2D _destinationArrow;
	private Player _player;
	private float? _destinationX;
	private (SkillActionId ActionId, Node2D Target)? _pendingInteraction;

	public event Action<SkillActionId> SkillReached;
	public event Action MovementStarted;

	public SkillActionId? PreviewActionId { get; private set; }

	private float PixelsPerSecond => TilesPerSecond * _terrain.TileSet.TileSize.X;

	public override void _Ready()
	{
		_terrain = GetNode<TileMapLayer>("Ground/Terrain");
		var halfTile = Vector2.Up * (_terrain.TileSet.TileSize.Y / 2f);
		foreach (var cell in _terrain.GetUsedCells())
		{
			var top = _terrain.ToGlobal(_terrain.MapToLocal(cell) + halfTile);
			if (!_surfaceByColumn.TryGetValue(cell.X, out var surface) || top.Y < surface.Y)
				_surfaceByColumn[cell.X] = top;
		}

		PreviewActionId = GetChildren().OfType<TreeTarget>().FirstOrDefault(target => target.IsVisibleInTree())?.ActionId;
		_destinationArrow = GetNode<Sprite2D>("DestinationArrow");
		_player = GetNode<Player>("Player");
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
			return;

		for (var i = GetChildCount() - 1; i >= 0; i--)
		{
			if (GetChild(i) is not TreeTarget target || !target.ContainsPoint(click.Position))
				continue;

			PreviewActionId = target.ActionId;
			_destinationArrow.Hide();
			MoveTo(target.GetApproachX(_player.GlobalPosition.X), (target.ActionId, target));
			SetInputAsHandled();
			return;
		}

		var cell = _terrain.LocalToMap(_terrain.MakeCanvasPositionLocal(click.Position));
		if (_terrain.GetCellSourceId(cell) == -1)
			return;

		var surface = _surfaceByColumn[cell.X];
		_destinationArrow.GlobalPosition = surface + Vector2.Up * (_terrain.TileSet.TileSize.Y / 2f);
		_destinationArrow.Show();
		MoveTo(surface.X);
		SetInputAsHandled();
	}

	public override void _Process(double delta)
	{
		if (_destinationX is not float destination)
			return;

		var x = Mathf.MoveToward(_player.GlobalPosition.X, destination, PixelsPerSecond * (float)delta);
		var column = _terrain.LocalToMap(_terrain.ToLocal(new Vector2(x, 0))).X;
		if (!_surfaceByColumn.TryGetValue(column, out var surface))
		{
			_pendingInteraction = null;
			Arrive();
			return;
		}

		_player.GlobalPosition = new Vector2(x, surface.Y);
		if (x == destination)
			Arrive();
	}

	public void Refresh(PlayerState player)
	{
		if (_destinationX is null)
			_player.PlayActivity(player);
	}

	public void ShowLogReward()
	{
		const double flightSeconds = 0.8;
		const double fadeSeconds = 0.3;
		var log = new Sprite2D
		{
			Texture = LogTexture,
			Position = _player.ToGlobal(new Vector2(18, -24))
		};
		AddChild(log);

		var flight = log.CreateTween();
		flight.TweenProperty(log, "position:y", log.Position.Y - 48, flightSeconds)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		flight.Parallel().TweenProperty(log, "position:x", _player.GlobalPosition.X, flightSeconds);
		flight.Parallel().TweenProperty(log, "modulate:a", 0f, fadeSeconds).SetDelay(flightSeconds - fadeSeconds);
		flight.TweenCallback(Callable.From(log.QueueFree));
	}

	private void MoveTo(float x, (SkillActionId ActionId, Node2D Target)? interaction = null)
	{
		_pendingInteraction = interaction;
		if (_player.GlobalPosition.X == x)
		{
			Arrive();
			return;
		}

		_destinationX = x;
		MovementStarted?.Invoke();
		_player.Face(x);
		_player.PlayWalk();
	}

	private void Arrive()
	{
		_destinationArrow.Hide();
		var wasWalking = _destinationX.HasValue;
		var pending = _pendingInteraction;
		_destinationX = null;
		_pendingInteraction = null;

		if (pending is { } interaction && IsInstanceValid(interaction.Target) && interaction.Target.IsVisibleInTree())
		{
			_player.Face(interaction.Target.GlobalPosition.X);
			SkillReached?.Invoke(interaction.ActionId);
		}
		else if (wasWalking)
		{
			_player.PlayIdle();
		}
	}
}
