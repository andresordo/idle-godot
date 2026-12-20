using System.Collections.Generic;
using System.Linq;
using Godot;
using Idle.Simulation;

[Tool]
public partial class Island : GeneratedMeshInstance3D
{
	public readonly record struct Destination(Vector3 Position, Vector2I Target, SkillActionId? Action);

	[Export] public Material LandMaterial { get; set; }
	[Export] public Material WaterMaterial { get; set; }
	[Export] public int MaxWalkableHeight { get; set; } = TerrainMap.MaxHeight;

	public BearCave Doorway { get; private set; }

	[Export] public TerrainMap Map
	{
		get;
		set
		{
			if (IsInsideTree())
				ObserveMap(false);
			field = value;
			if (IsInsideTree())
				ObserveMap(true);
			if (IsNodeReady())
				RebuildTerrain();
		}
	}

	private readonly List<Vector2I?> _cellsByQuad = [];
	private readonly List<Vector2I?> _trunksByQuad = [];
	private readonly List<bool> _oakTrunkByQuad = [];
	private IslandNavigation _navigation;
	private TriangleMesh _treePickingMesh;
	private ArrayMesh _oakMesh;

	public void SetActive(bool active)
	{
		Visible = active;
		ProcessMode = active ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
	}

	private void ObserveMap(bool enabled)
	{
		if (Map == null)
			return;

		var rebuild = new Callable(this, MethodName.RebuildTerrain);
		if (Map.IsConnected(Resource.SignalName.Changed, rebuild) == enabled)
			return;

		if (enabled)
			Map.Connect(Resource.SignalName.Changed, rebuild);
		else
			Map.Disconnect(Resource.SignalName.Changed, rebuild);
	}

	public override void _EnterTree() => ObserveMap(true);

	public override void _ExitTree()
	{
		ObserveMap(false);
		RequestReady();
	}

	public override void _Ready() => RebuildTerrain();

	private void RebuildTerrain()
	{
		_cellsByQuad.Clear();
		_trunksByQuad.Clear();
		_treePickingMesh?.Dispose();
		_treePickingMesh = null;
		Doorway = null;
		var grass = GetNodeOrNull<MeshInstance3D>("GrassTufts");
		if (Map is not { IsValid: true })
		{
			_navigation = null;
			Mesh = null;
			if (grass != null)
				grass.Mesh = null;
			return;
		}

		var cells = Engine.IsEditorHint() ? [] : Map.Cells().Select(Coordinates);
		_navigation = new IslandNavigation(cells, GetSurface);
		var trees = new List<MeshInstance3D>();
		foreach (var node in GetChildren().OfType<Node3D>())
		{
			if (node is BearCave cave)
			{
				Doorway = cave;
				foreach (var cell in cave.OccupiedCells())
					_navigation.Block(Coordinates(cell));
			}
			else if (node.IsInGroup("npcs"))
				_navigation.Block(Coordinates(CellOf(node)));
			else if (node is MeshInstance3D tree && tree.IsInGroup("oaks"))
			{
				_oakMesh ??= TerrainGeometry.CreateOakMesh(_oakTrunkByQuad);
				tree.Mesh = _oakMesh;
				_navigation.AddTree(Coordinates(CellOf(tree)));
				trees.Add(tree);
			}
		}

		Mesh = TerrainGeometry.CreateTerrainMesh(Map, LandMaterial, WaterMaterial, IsOccupied, _cellsByQuad);
		if (grass != null)
			grass.Mesh = TerrainGeometry.CreateGrassMesh(Map, IsOccupied);
		if (!Engine.IsEditorHint() && trees.Count > 0)
			BuildTreePickingMesh(trees);
	}

	private static Vector2I CellOf(Node3D node) =>
		new(Mathf.RoundToInt(node.Position.X), Mathf.RoundToInt(node.Position.Z));

	private static (int X, int Z) Coordinates(Vector2I cell) => (cell.X, cell.Y);

	private IslandNavigation.Surface? GetSurface((int X, int Z) cell)
	{
		var terrain = Map.GetCell(new Vector2I(cell.X, cell.Z));
		return terrain.Material == TerrainMaterial.Empty
			? null : new IslandNavigation.Surface(terrain.Height, terrain.SurfaceHeight, terrain.Material == TerrainMaterial.Water);
	}

	private bool IsOccupied(Vector2I cell) => _navigation.IsOccupied(Coordinates(cell));

	private void BuildTreePickingMesh(List<MeshInstance3D> trees)
	{
		var oakFaces = _oakMesh.GetFaces();
		var faces = new List<Vector3>(trees.Count * oakFaces.Length);
		foreach (var tree in trees)
		{
			var cell = CellOf(tree);
			faces.AddRange(tree.Transform * oakFaces);
			foreach (var isTrunk in _oakTrunkByQuad)
				_trunksByQuad.Add(isTrunk ? cell : null);
		}

		_treePickingMesh = new TriangleMesh();
		_treePickingMesh.CreateFromFaces(faces.ToArray());
	}

	public (Vector2I? Cell, Node3D Target) Pick(Vector3 rayOrigin, Vector3 rayEnd)
	{
		if (Mesh?.GenerateTriangleMesh() is not { } terrain)
			return default;

		var start = ToLocal(rayOrigin);
		var end = ToLocal(rayEnd);
		Vector2I? cell = null;
		using var terrainHit = terrain.IntersectSegment(start, end);
		if (terrainHit.Count > 0)
		{
			end = terrainHit["position"].AsVector3();
			cell = _cellsByQuad[terrainHit["face_index"].AsInt32() / 2];
		}

		using var treeHit = _treePickingMesh?.IntersectSegment(start, end);
		if (treeHit is { Count: > 0 })
		{
			end = treeHit["position"].AsVector3();
			cell = _trunksByQuad[treeHit["face_index"].AsInt32() / 2] ?? cell;
		}

		Bee closest = null;
		foreach (var bee in GetChildren().OfType<Bee>())
		{
			var intersection = Geometry3D.SegmentIntersectsSphere(start, end, bee.PickCenter, 0.55f);
			if (intersection.Length == 0)
				continue;

			closest = bee;
			end = intersection[0];
		}

		foreach (var bear in GetChildren().OfType<Bear>())
			if (bear.Hits(rayOrigin, ToGlobal(end)))
				return (null, bear);

		if (closest != null)
			return (null, closest);
		if (Doorway != null && Doorway.HitsOpening(start, end))
			return (null, Doorway);
		return (cell, null);
	}

	public Destination? FindDestination(Vector2 start, Vector2I cell)
	{
		if (_navigation?.FindDestination(new(start.X, start.Y), Coordinates(cell), MaxWalkableHeight) is not { } destination)
			return null;

		var position = destination.Position;
		return new Destination(new Vector3(position.X, position.Y, position.Z), cell, destination.Action);
	}

	public float? GetReachableHeight(Vector2 start, Vector2 end) =>
		_navigation?.GetReachableHeight(new(start.X, start.Y), new(end.X, end.Y), MaxWalkableHeight);
}
