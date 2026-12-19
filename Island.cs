using System;
using System.Collections.Generic;
using Godot;

[Tool]
public partial class Island : MeshInstance3D
{
	private enum Tile { Grass, Dirt, Stone, Sand, OakLog, OakLogTop, Water, Path, OakPlanks, OakLeaves }

	private const int BaseHeight = -1;
	private static readonly Vector2I Origin = new(-20, -20);
	private static readonly Vector2I[] Sides = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];

	private static readonly string[] Layout =
	[
		"...............sssssswwwsss..............",
		"............GGGGGGGswwwwwsss.............",
		"..........GGGGGGGGGGswwwwwsss............",
		".........GGGG333GGGGgswwwwssssss.........",
		".......sGGG3344433GGGGwwwwwssGGGs........",
		".......GGG334455433GGGgwwwwgGGGGGGs......",
		".....ssGGG34454443GGGGgwwwwgGG33GGGs.....",
		"....ssGGG33344433GGGGgwwwwggG3343GGG.....",
		"....ssGGGG333333GGGGglwwwwlGG34433GGs....",
		".....ssGGGGGGGGGpppppbbbbbbpGG333GGgsss..",
		"....sssgGGGGGGgppppppbbbbbbppGGGGGGgggs..",
		"..sssspggGGGGgpppGGGGlwwwwlpppGGGgggggss.",
		"..sgssppppppppppGGG33GGswwwgpppggggggsss.",
		".sssGGGGggggpppGGG333GGswwwwgppgGGGGgs...",
		".sgGGG33GGgggppgGGGGGGGswwwwgppGGGGGGG...",
		".sGGG3343GGggppggGGGgGggwwwggppGG33GGGs..",
		"sGGG34443GGggppggggggggwwwwggppG33443GGs.",
		"sGG33333GGGggpppgggggggwwwgggppG34433Gss.",
		"sGGGGGGGGGppppppppggglwwwwlgpppGG333GGgss",
		".ssGGGGGpppppppppppppbbbbbbpppgGGGGGGgggs",
		".sssggggpppGGGgggppppbbbbbbppppgGGGGggggs",
		"..sggggpppGGGGGgpppgglwwwwlppppggg12gggss",
		".ssggggppGG33GGGppgggwwwwgppppppp1221gss.",
		"ssggpppppG3433GGppgggwwwgpppggpppp21ggs..",
		"ssggppppGG333GGgppg1wwwsgppggGGGppgggss..",
		".sgggpppgGGGGGggpp22wwwspppGGGGpppgggs...",
		".ssg22ppgggGGggppp1wwwwsppGGG33ppGGggss..",
		"..s123ppppgggggppggwwwggppGG3333GGGggss..",
		"..s1221pppppppppppwwwwggppgGG33433GGss...",
		"...sssgggpppppppplwwwwlgppgggGG333GGs....",
		"...ssssggGGGgggppbbbbbbppppgggGGGGGss....",
		"....sssGGGGGGGgppbbbbbbpppppgggppggs.....",
		"......GGG333GGGgplwwwwlgpppppppppssss....",
		".......G33443GGGppgwwwwgpggpppppssss.....",
		".......334433GGGgpswwwwgpggg12sssss......",
		"........G33GGGGgggswwwwppgg1223ss........",
		"..........GGGsssggwwwwgppg12331..........",
		"...........ssssssswwwwgggss12............",
		"..............ssswwwwgsssssss............",
		"...............sswwwwssssss..............",
		"...............ssswwwsss................."
	];

	private readonly List<Vector3> _blockTopsByQuad = [];
	private readonly HashSet<Vector2I> _treeCells = [];
	private TriangleMesh _pickingMesh;

	public override void _Ready()
	{
		_blockTopsByQuad.Clear();
		var orientations = new Random(87);
		using var surface = new SurfaceTool();
		surface.Begin(Mesh.PrimitiveType.Triangles);
		for (var z = 0; z < Layout.Length; z++)
		for (var x = 0; x < Layout[z].Length; x++)
		{
			var cell = new Vector2I(x, z);
			var (height, tile) = Column(cell);
			if (height == BaseHeight)
				continue;

			var world = cell + Origin;
			var top = new Vector3(world.X, height, world.Y);
			var orientation = tile switch
			{
				Tile.OakPlanks => 1,
				Tile.Water or Tile.OakLogTop => 0,
				_ => orientations.Next(8)
			};
			_blockTopsByQuad.Add(top);
			AddFace(surface, top, Vector3.Up, tile, orientation: orientation);

			var sideTile = tile switch
			{
				Tile.Grass or Tile.Path => Tile.Dirt,
				Tile.OakLogTop or Tile.OakPlanks => Tile.OakLog,
				_ => tile
			};

			foreach (var side in Sides)
			{
				var normal = new Vector3(side.X, 0, side.Y);
				var neighborHeight = Column(cell + side).Height;
				for (var y = height; y > neighborHeight; y--)
				{
					var center = new Vector3(world.X, y - 0.5f, world.Y) + normal * 0.5f;
					_blockTopsByQuad.Add(top);
					AddFace(surface, center, normal, sideTile, tile == Tile.Grass && y == height);
				}
			}
		}
		surface.Index();
		Mesh = surface.Commit();
		if (!Engine.IsEditorHint())
			_pickingMesh = Mesh.GenerateTriangleMesh();

		var oak = CreateOakMesh();
		_treeCells.Clear();
		foreach (var name in new[] { "WestOak", "EastOak" })
		{
			var tree = GetNode<MeshInstance3D>(name);
			tree.Mesh = oak;
			_treeCells.Add(new Vector2I(Mathf.RoundToInt(tree.Position.X), Mathf.RoundToInt(tree.Position.Z)));
		}
	}

	private static ArrayMesh CreateOakMesh()
	{
		const int trunkHeight = 3;
		const float leafInset = 1f / 16f;
		const int halfTurn = 2 | 4;
		using var surface = new SurfaceTool();
		surface.Begin(Mesh.PrimitiveType.Triangles);
		for (var y = 0; y < trunkHeight; y++)
		foreach (var side in Sides)
		{
			var normal = new Vector3(side.X, 0, side.Y);
			AddFace(surface, Vector3.Up * (y + 0.5f) + normal * 0.5f, normal, Tile.OakLog);
		}
		AddFace(surface, Vector3.Up * trunkHeight, Vector3.Up, Tile.OakLogTop);

		var orientations = new Random(41);
		Vector3[] normals = [Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back];
		void AddLeafLayer(int y, int radiusSquared)
		{
			for (var z = -2; z <= 2; z++)
			for (var x = -2; x <= 2; x++)
			{
				if (x * x + z * z > radiusSquared)
					continue;

				var center = new Vector3(x, y + 0.5f, z);
				foreach (var normal in normals)
				{
					var face = center + normal * 0.5f;
					var orientation = orientations.Next(8);
					AddFace(surface, face, normal, Tile.OakLeaves, orientation: orientation);
					if (normal == Vector3.Up)
						AddFace(surface, face - normal * leafInset, normal, Tile.OakLeaves, orientation: orientation ^ halfTurn);
				}
			}
		}

		AddLeafLayer(trunkHeight, 4);
		AddLeafLayer(trunkHeight + 1, 5);
		AddLeafLayer(trunkHeight + 2, 2);
		surface.Index();
		return surface.Commit();
	}

	public Vector3? PickBlock(Vector3 rayOrigin, Vector3 rayDirection)
	{
		using var hit = _pickingMesh.IntersectRay(ToLocal(rayOrigin), GlobalBasis.Inverse() * rayDirection);
		if (hit.Count == 0)
			return null;

		return _blockTopsByQuad[hit["face_index"].AsInt32() / 2];
	}

	public bool CanWalkTo(Vector2 start, Vector2I target)
	{
		var cell = (Vector2I)start.Round();
		var step = (target - cell).Sign();
		var distance = ((Vector2)target - start).Abs();
		while (cell != target)
		{
			var nextX = cell.X == target.X ? float.PositiveInfinity
				: Mathf.Abs(cell.X + step.X * 0.5f - start.X) / distance.X;
			var nextZ = cell.Y == target.Y ? float.PositiveInfinity
				: Mathf.Abs(cell.Y + step.Y * 0.5f - start.Y) / distance.Y;
			if (nextX <= nextZ)
				cell.X += step.X;
			if (nextZ <= nextX)
				cell.Y += step.Y;

			if (GetWalkableHeight(cell) is null)
				return false;
		}

		return true;
	}

	public int? GetWalkableHeight(Vector2I cell)
	{
		var height = Column(cell - Origin).Height;
		return height == BaseHeight || _treeCells.Contains(cell) ? null : height;
	}

	private static (int Height, Tile Tile) Column(Vector2I cell)
	{
		if (cell.Y < 0 || cell.Y >= Layout.Length || cell.X < 0 || cell.X >= Layout[cell.Y].Length)
			return (BaseHeight, default);

		var symbol = Layout[cell.Y][cell.X];
		return symbol switch
		{
			'.' => (BaseHeight, default),
			's' => (0, Tile.Sand),
			'w' => (0, Tile.Water),
			'p' => (1, Tile.Path),
			'b' => (1, Tile.OakPlanks),
			'l' => (2, Tile.OakLogTop),
			'd' => (1, Tile.Dirt),
			'g' => (1, Tile.Grass),
			'G' => (2, Tile.Grass),
			>= '1' and <= '9' => (symbol - '0', Tile.Stone),
			_ => throw new InvalidOperationException($"Unknown island tile '{symbol}' at {cell}.")
		};
	}

	private static void AddFace(SurfaceTool surface, Vector3 center, Vector3 normal, Tile tile, bool grassLip = false, int orientation = 0)
	{
		var right = normal.Y != 0 ? Vector3.Right : Vector3.Up.Cross(normal);
		var down = right.Cross(normal);
		var corner = center - (right + down) * 0.5f;
		surface.SetNormal(normal);
		surface.SetUV2(new Vector2((int)tile, grassLip ? 1 : 0));

		void Vertex(Vector2 uv)
		{
			var texel = (orientation & 1) == 0 ? uv : new Vector2(uv.Y, uv.X);
			if ((orientation & 2) != 0)
				texel.X = 1 - texel.X;
			if ((orientation & 4) != 0)
				texel.Y = 1 - texel.Y;
			surface.SetUV(texel);
			surface.AddVertex(corner + right * uv.X + down * uv.Y);
		}

		Vertex(Vector2.Zero);
		Vertex(Vector2.Right);
		Vertex(Vector2.One);
		Vertex(Vector2.Zero);
		Vertex(Vector2.One);
		Vertex(Vector2.Down);
	}
}
