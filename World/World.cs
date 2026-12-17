using System;
using System.Collections.Generic;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class World : SubViewport
{
	private const float TilesPerSecond = 6.5f;

	private readonly Dictionary<int, Vector2> _surfaceByColumn = new();
	private Node2D _area;
	private AreaId? _areaId;
	private TileMapLayer _terrain;
	private Sprite2D _destinationArrow;
	private Player _player;
	private float? _destinationX;
	private Node2D _pendingInteraction;
	private Dialogues _dialogues;
	private (NpcTarget Target, DialogueSession Dialogue)? _interaction;

	public event Action<SkillActionId> SkillReached;
	public event Action ActivityStopRequested;

	public (Vector2 Position, string Text, MerchantId Merchant)? CurrentInteraction => _interaction is { } current
		? (CanvasTransform * current.Target.SpeechPosition, current.Dialogue?.CurrentLine, current.Target.Merchant)
		: null;

	private float PixelsPerSecond => TilesPerSecond * _terrain.TileSet.TileSize.X;

	public override void _Ready()
	{
		_destinationArrow = GetNode<Sprite2D>("DestinationArrow");
		_player = GetNode<Player>("Player");
		_dialogues = new Dialogues(LoadDialogueDefinitions());
		TravelTo(AreaId.Forest);
	}

	private void TravelTo(AreaId destination)
	{
		_interaction = null;
		ClearMovement();

		var path = $"res://World/Areas/{destination}.tscn";
		var scene = GD.Load<PackedScene>(path)
			?? throw new InvalidOperationException($"Cannot load {path}.");
		var nextArea = scene.Instantiate<Node2D>();
		var terrain = nextArea.GetNodeOrNull<TileMapLayer>("Ground/Terrain");
		var spawn = nextArea.GetNodeOrNull<Marker2D>("SpawnPoint");
		if (terrain?.TileSet == null || spawn == null)
		{
			nextArea.Free();
			throw new InvalidOperationException($"{path} requires Ground/Terrain with a tile set and a SpawnPoint marker.");
		}

		var container = GetNode<Node2D>("ActiveArea");
		if (_area != null)
		{
			container.RemoveChild(_area);
			_area.QueueFree();
		}

		_area = nextArea;
		container.AddChild(_area);
		SetTerrain(terrain);
		PlacePlayer(_areaId, spawn.GlobalPosition);
		_areaId = destination;
		_player.PlayIdle();
	}

	private void PlacePlayer(AreaId? origin, Vector2 spawn)
	{
		foreach (var child in _area.GetChildren())
		{
			if (child is not Portal portal || portal.Destination != origin || !portal.IsVisibleInTree())
				continue;

			var column = _terrain.LocalToMap(_terrain.ToLocal(portal.GlobalPosition)).X;
			var direction = spawn.X < portal.GlobalPosition.X ? -1 : 1;
			if (!_surfaceByColumn.TryGetValue(column + direction, out var arrival)
				&& !_surfaceByColumn.TryGetValue(column - direction, out arrival))
				continue;

			var awayFromPortal = arrival.X - portal.GlobalPosition.X;
			_player.GlobalPosition = arrival;
			_player.Face(arrival.X + awayFromPortal);
			return;
		}

		_player.GlobalPosition = spawn;
	}

	private void SetTerrain(TileMapLayer terrain)
	{
		_terrain = terrain;
		_surfaceByColumn.Clear();
		var halfTile = Vector2.Up * (_terrain.TileSet.TileSize.Y / 2f);
		foreach (var cell in _terrain.GetUsedCells())
		{
			var top = _terrain.ToGlobal(_terrain.MapToLocal(cell) + halfTile);
			if (!_surfaceByColumn.TryGetValue(cell.X, out var surface) || top.Y < surface.Y)
				_surfaceByColumn[cell.X] = top;
		}
	}

	private static IEnumerable<DialogueDefinition> LoadDialogueDefinitions()
	{
		const string folder = "res://Content/Dialogues";
		foreach (var file in DirAccess.GetFilesAt(folder))
		{
			if (!file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
				continue;

			var path = $"{folder}/{file}";
			using var source = FileAccess.Open(path, FileAccess.ModeFlags.Read)
				?? throw new InvalidOperationException($"Cannot read {path} ({FileAccess.GetOpenError()}).");
			yield return DialogueLoader.Load(source.GetAsText());
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
			return;

		for (var i = _area.GetChildCount() - 1; i >= 0; i--)
		{
			switch (_area.GetChild(i))
			{
				case Portal portal when portal.ContainsPoint(click.Position):
					MoveTo(portal.GlobalPosition.X, portal);
					break;
				case TreeTarget tree when tree.ContainsPoint(click.Position):
					MoveTo(tree.GetApproachX(_player.GlobalPosition.X), tree);
					break;
				case NpcTarget npc when npc.ContainsPoint(click.Position):
					MoveTo(npc.GetApproachX(_player.GlobalPosition.X, _terrain.TileSet.TileSize.X), npc);
					break;
				default:
					continue;
			}

			SetInputAsHandled();
			return;
		}

		var terrainPosition = _terrain.MakeCanvasPositionLocal(click.Position);
		var cell = _terrain.LocalToMap(terrainPosition);
		var tile = _terrain.GetCellTileData(cell);
		if (tile == null)
			return;

		SetInputAsHandled();
		if (IsPondWater(tile, click.Position))
		{
			MoveTo(_terrain.ToGlobal(terrainPosition).X, _terrain);
			return;
		}

		var surface = _surfaceByColumn[cell.X];
		_destinationArrow.GlobalPosition = surface + Vector2.Up * (_terrain.TileSet.TileSize.Y / 2f);
		_destinationArrow.Show();
		MoveTo(surface.X);
	}

	private bool IsPondWater(TileData tile, Vector2 viewportPosition)
	{
		if (_areaId != AreaId.FishingPond || tile.Terrain < 0
			|| _terrain.TileSet.GetTerrainName(tile.TerrainSet, tile.Terrain) != "Water")
			return false;

		var bridge = _area.GetNode<TileMapLayer>("Ground/Footbridge");
		var cell = bridge.LocalToMap(bridge.MakeCanvasPositionLocal(viewportPosition));
		return bridge.GetCellSourceId(cell) == -1;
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
		if (_interaction is { } current && (!IsInstanceValid(current.Target) || !current.Target.IsVisibleInTree()))
			_interaction = null;

		_player.RefreshEquipment(player);
		if (_destinationX is null)
			_player.PlayActivity(player);
	}

	public void ShowRewards(Texture2D icon, bool leveledUp)
	{
		if (leveledUp)
			_player.ShowLevelUp();
		if (icon == null)
			return;

		const double flightSeconds = 0.8;
		const double fadeSeconds = 0.3;
		var offset = new Vector2(leveledUp ? 42 : 18, -24);
		var item = new Sprite2D
		{
			Texture = icon,
			Position = _area.ToLocal(_player.ToGlobal(offset)),
			ZIndex = 1
		};
		_area.AddChild(item);

		var flight = item.CreateTween();
		flight.TweenProperty(item, "position:y", item.Position.Y - 48, flightSeconds)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		if (!leveledUp)
			flight.Parallel().TweenProperty(item, "position:x", _area.ToLocal(_player.GlobalPosition).X, flightSeconds);
		flight.Parallel().TweenProperty(item, "modulate:a", 0f, fadeSeconds).SetDelay(flightSeconds - fadeSeconds);
		flight.TweenCallback(Callable.From(item.QueueFree));
	}

	private void MoveTo(float x, Node2D interaction = null)
	{
		if (interaction != null)
			_destinationArrow.Hide();
		if (_interaction is { } current && (interaction != current.Target || x != _player.GlobalPosition.X))
			_interaction = null;

		_pendingInteraction = interaction;
		if (_player.GlobalPosition.X == x)
		{
			if (interaction is null or NpcTarget or Portal)
				ActivityStopRequested?.Invoke();
			Arrive();
			return;
		}

		_destinationX = x;
		ActivityStopRequested?.Invoke();
		_player.Face(x);
		_player.PlayWalk();
	}

	private void ClearMovement()
	{
		_destinationArrow.Hide();
		_destinationX = null;
		_pendingInteraction = null;
	}

	private void Arrive()
	{
		var pending = IsInstanceValid(_pendingInteraction) && _pendingInteraction.IsVisibleInTree()
			? _pendingInteraction
			: null;
		if (pending is Portal portal)
		{
			TravelTo(portal.Destination);
			return;
		}

		var wasWalking = _destinationX.HasValue;
		ClearMovement();
		if (pending == _terrain)
		{
			SkillReached?.Invoke(SkillActions.FishPond.Id);
		}
		else if (pending != null)
		{
			_player.Face(pending.GlobalPosition.X);
			if (pending is TreeTarget tree)
				SkillReached?.Invoke(tree.ActionId);
			else if (pending is NpcTarget npc)
				InteractWith(npc);
		}
		else if (wasWalking)
		{
			_player.PlayIdle();
		}
	}

	public void DismissNpcMenu()
	{
		if (_interaction is { Dialogue: null })
			_interaction = null;
	}

	private void InteractWith(NpcTarget npc)
	{
		if (_interaction is { Dialogue: { } dialogue } current && current.Target == npc)
		{
			dialogue.Advance();
			if (dialogue.HasEnded)
				_interaction = null;
			return;
		}

		_interaction = (npc, npc.DialogueId is { } id ? new DialogueSession(_dialogues[id]) : null);
	}
}
