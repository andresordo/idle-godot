using System;
using System.Collections.Generic;
using Godot;

internal static class TerrainGeometry
{
	private enum Tile { Grass, Dirt, Stone, Sand, OakLog, OakLogTop, Water, Path, OakPlanks, OakLeaves }
	private enum FaceDetail { Submerged = -1, None = 0, GrassLip = 1 }

	private const int BaseHeight = -1;
	private static readonly Vector2I[] Sides = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];

	private static readonly Vector3I[] BlockNormals =
		[Vector3I.Up, Vector3I.Down, Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back];
	private static readonly Vector2[] FaceUvs = [Vector2.Zero, Vector2.Right, Vector2.One, Vector2.Zero, Vector2.One, Vector2.Down];

	public static ArrayMesh CreateTerrainMesh(TerrainMap map, Material landMaterial, Material waterMaterial,
		Func<Vector2I, bool> isOccupied, List<Vector2I?> cellsByQuad)
	{
		using var land = new SurfaceTool();
		land.Begin(Mesh.PrimitiveType.Triangles);
		var waterFaces = new List<(Vector3 Center, Vector3 Normal, float Height, Vector2I? Cell)>();
		var shoreline = new HashSet<Vector3>();

		foreach (var world in map.Cells())
		{
			var column = map.GetCell(world);
			var (material, height) = column;
			if (material == TerrainMaterial.Empty)
				continue;

			Vector2I? pickCell = isOccupied(world) ? null : world;
			if (material == TerrainMaterial.Water)
				waterFaces.Add((new Vector3(world.X, column.SurfaceHeight, world.Y), Vector3.Up, 1, pickCell));

			var above = TerrainMaterial.Empty;
			for (var y = height; y >= BaseHeight; y--)
			{
				var layer = y == BaseHeight ? TerrainMaterial.Stone : map.GetLayer(world, column, y);
				if (layer != TerrainMaterial.Water && above is (TerrainMaterial.Empty or TerrainMaterial.Water))
				{
					var center = new Vector3(world.X, y, world.Y);
					AddTopFace(land, center, layer, above == TerrainMaterial.Water, map.GetTextureOrientation(world));
					cellsByQuad.Add(pickCell);
				}
				above = layer;
			}

			foreach (var side in Sides)
			{
				var normal = new Vector3(side.X, 0, side.Y);
				var edge = new Vector3(world.X, 0, world.Y) + normal * 0.5f;
				var neighborCell = world + side;
				var neighbor = map.GetCell(neighborCell);
				for (var y = height; y > BaseHeight; y--)
				{
					var layer = map.GetLayer(world, column, y);
					var adjacent = map.GetLayer(neighborCell, neighbor, y);
					if (layer == TerrainMaterial.Water)
					{
						var top = y == height ? column.SurfaceHeight : y;
						var bottom = adjacent == TerrainMaterial.Empty ? y - 1 : neighbor.SurfaceHeight;
						if (top > bottom)
							waterFaces.Add((edge with { Y = (top + bottom) * 0.5f }, normal, top - bottom, pickCell));
						continue;
					}
					if (adjacent is not (TerrainMaterial.Empty or TerrainMaterial.Water))
						continue;

					if (neighbor.Material == TerrainMaterial.Water && y == neighbor.Height)
					{
						var waterline = edge with { Y = neighbor.SurfaceHeight };
						var halfWidth = Vector3.Up.Cross(normal) * 0.5f;
						shoreline.Add(waterline - halfWidth);
						shoreline.Add(waterline);
						shoreline.Add(waterline + halfWidth);
					}

					var center = edge with { Y = y - 0.5f };
					AddSideFace(land, center, normal, layer, y == height);
					cellsByQuad.Add(pickCell);
				}
			}
		}

		ArrayMesh mesh = null;
		if (cellsByQuad.Count > 0)
		{
			land.SetMaterial(landMaterial);
			land.Index();
			mesh = land.Commit();
		}
		if (waterFaces.Count > 0)
		{
			using var water = new SurfaceTool();
			water.Begin(Mesh.PrimitiveType.Triangles);
			foreach (var (center, normal, height, cell) in waterFaces)
			{
				AddWaterFace(water, center, normal, height, shoreline);
				cellsByQuad.Add(cell);
			}
			water.SetMaterial(waterMaterial);
			water.Index();
			mesh = water.Commit(mesh);
		}
		return mesh;
	}

	public static ArrayMesh CreateGrassMesh(TerrainMap map, Func<Vector2I, bool> isOccupied)
	{
		const float tuftWidth = 11f / 16f;
		const float tuftHeight = 8f / 16f;
		const int maxTuftsPerCell = 7;
		using var patches = new FastNoiseLite { Frequency = 0.14f, Seed = 41 };
		using var warmth = new FastNoiseLite { Frequency = 0.48f, Seed = 73 };
		using var random = new RandomNumberGenerator();
		using var variation = new RandomNumberGenerator();
		using var surface = new SurfaceTool();
		surface.Begin(Mesh.PrimitiveType.Triangles);
		var hasGrass = false;
		foreach (var cell in map.Cells())
		{
			var terrain = map.GetCell(cell);
			if (terrain.Material != TerrainMaterial.Grass || isOccupied(cell))
				continue;

			float Extent(Vector2I side) => map.GetCell(cell + side) == terrain ? 0.5f : 0.32f;
			var left = cell.X - Extent(Vector2I.Left);
			var right = cell.X + Extent(Vector2I.Right);
			var back = cell.Y - Extent(Vector2I.Up);
			var front = cell.Y + Extent(Vector2I.Down);
			random.Seed = (ulong)(uint)cell.X << 32 | (uint)cell.Y;
			variation.Seed = random.Seed ^ 73UL;
			for (var i = 0; i < maxTuftsPerCell; i++)
			{
				var root = new Vector3(random.RandfRange(left, right), terrain.Height, random.RandfRange(back, front));
				var density = Mathf.Clamp(0.42f + 1.8f * patches.GetNoise2D(root.X, root.Z), 0, 1);
				if (random.Randf() >= density)
					continue;

				var scale = random.RandfRange(0.72f, 1.12f) * Mathf.Lerp(0.65f, 1f, density);
				var angle = Mathf.DegToRad(random.RandfRange(10, 80));
				var halfWidth = Vector3.Right.Rotated(Vector3.Up, angle) * (scale * tuftWidth / 2);
				var height = scale * tuftHeight * (variation.Randf() < 0.2f ? 1.25f : 1f);
				var yellow = warmth.GetNoise2D(root.X, root.Z) + variation.RandfRange(-0.15f, 0.15f);
				var strawBlend = yellow switch
				{
					> 0.55f => 1f,
					> 0.26f => 0.23f,
					_ => 0f
				};
				surface.SetUV2(new Vector2(strawBlend, 0));
				AddGrassPlane(surface, root, halfWidth, Vector3.Up * height);
				hasGrass = true;
			}
		}
		if (!hasGrass)
			return null;

		surface.Index();
		return surface.Commit();
	}

	private static void AddGrassPlane(SurfaceTool surface, Vector3 root, Vector3 right, Vector3 up)
	{
		foreach (var uv in FaceUvs)
		{
			surface.SetUV(uv);
			surface.AddVertex(root + right * (2 * uv.X - 1) + up * (1 - uv.Y));
		}
	}

	public static ArrayMesh CreateStoneMesh(HashSet<Vector3I> blocks)
	{
		using var surface = new SurfaceTool();
		surface.Begin(Mesh.PrimitiveType.Triangles);
		foreach (var block in blocks)
		foreach (var normal in BlockNormals)
		{
			if (blocks.Contains(block + normal))
				continue;

			var center = (Vector3)block + Vector3.Up * 0.5f;
			AddFace(surface, center + (Vector3)normal * 0.5f, normal, Tile.Stone);
		}
		surface.Index();
		return surface.Commit();
	}

	public static ArrayMesh CreateOakMesh(List<bool> trunkByQuad)
	{
		const int trunkHeight = 3;
		trunkByQuad.Clear();
		using var surface = new SurfaceTool();
		surface.Begin(Mesh.PrimitiveType.Triangles);

		void AddOakFace(Vector3 center, Vector3 normal, Tile tile, int orientation = 0)
		{
			trunkByQuad.Add(tile is Tile.OakLog or Tile.OakLogTop);
			AddFace(surface, center, normal, tile, orientation: orientation);
		}

		for (var y = 0; y < trunkHeight; y++)
		foreach (Vector3 normal in BlockNormals)
		{
			if (normal.Y != 0)
				continue;
			AddOakFace(Vector3.Up * (y + 0.5f) + normal * 0.5f, normal, Tile.OakLog);
		}
		AddOakFace(Vector3.Up * trunkHeight, Vector3.Up, Tile.OakLogTop);

		var orientations = new Random(41);
		void AddLeafLayer(int y, int radiusSquared)
		{
			for (var z = -2; z <= 2; z++)
			for (var x = -2; x <= 2; x++)
			{
				if (x * x + z * z > radiusSquared)
					continue;

				var center = new Vector3(x, y + 0.5f, z);
				foreach (Vector3 normal in BlockNormals)
					AddOakFace(center + normal * 0.5f, normal, Tile.OakLeaves, orientations.Next(8));
			}
		}

		AddLeafLayer(trunkHeight, 4);
		AddLeafLayer(trunkHeight + 1, 5);
		AddLeafLayer(trunkHeight + 2, 2);
		surface.Index();
		return surface.Commit();
	}

	private static void AddTopFace(SurfaceTool land, Vector3 center, TerrainMaterial material, bool submerged, int orientation)
	{
		var tile = TopTile(material);
		orientation = tile switch
		{
			Tile.OakPlanks => 1,
			Tile.OakLogTop => 0,
			_ => orientation
		};
		var detail = submerged ? FaceDetail.Submerged : FaceDetail.None;
		AddFace(land, center, Vector3.Up, tile, detail, orientation);
	}

	private static void AddSideFace(SurfaceTool land, Vector3 center, Vector3 normal, TerrainMaterial material, bool isTop)
	{
		var tile = material switch
		{
			TerrainMaterial.Grass or TerrainMaterial.Path => Tile.Dirt,
			TerrainMaterial.OakLog or TerrainMaterial.OakPlanks => Tile.OakLog,
			_ => TopTile(material)
		};
		var detail = isTop && material == TerrainMaterial.Grass ? FaceDetail.GrassLip : FaceDetail.None;
		AddFace(land, center, normal, tile, detail);
	}

	public static int GetTopTextureLayer(TerrainMaterial material) => (int)TopTile(material);

	private static Tile TopTile(TerrainMaterial material) => material switch
	{
		TerrainMaterial.Grass => Tile.Grass,
		TerrainMaterial.Dirt => Tile.Dirt,
		TerrainMaterial.Stone => Tile.Stone,
		TerrainMaterial.Sand => Tile.Sand,
		TerrainMaterial.Water => Tile.Water,
		TerrainMaterial.Path => Tile.Path,
		TerrainMaterial.OakPlanks => Tile.OakPlanks,
		TerrainMaterial.OakLog => Tile.OakLogTop,
		_ => throw new ArgumentOutOfRangeException(nameof(material))
	};

	private static void AddWaterFace(SurfaceTool water, Vector3 center, Vector3 normal, float height, HashSet<Vector3> shoreline)
	{
		var isTop = normal == Vector3.Up;
		var right = isTop ? Vector3.Right : Vector3.Up.Cross(normal);
		var down = isTop ? Vector3.Back : Vector3.Down * height;
		var corner = center - (right + down) * 0.5f;

		float TouchesLand(Vector3 direction) => isTop && shoreline.Contains(center + direction * 0.5f) ? 1 : 0;

		water.SetNormal(normal);
		water.SetColor(new Color(TouchesLand(Vector3.Left), TouchesLand(Vector3.Forward),
			TouchesLand(Vector3.Right), TouchesLand(Vector3.Back)));
		foreach (var uv in FaceUvs)
		{
			var position = corner + right * uv.X + down * uv.Y;
			water.SetUV(uv);
			water.SetUV2(isTop && shoreline.Contains(position) ? Vector2.Right : Vector2.Zero);
			water.AddVertex(position);
		}
	}

	private static void AddFace(SurfaceTool surface, Vector3 center, Vector3 normal, Tile tile,
		FaceDetail detail = FaceDetail.None, int orientation = 0)
	{
		var right = normal.Y != 0 ? Vector3.Right : Vector3.Up.Cross(normal);
		var down = right.Cross(normal);
		var corner = center - (right + down) * 0.5f;
		surface.SetNormal(normal);
		surface.SetUV2(new Vector2((int)tile, (int)detail));

		foreach (var uv in FaceUvs)
		{
			var texel = (orientation & 1) == 0 ? uv : new Vector2(uv.Y, uv.X);
			if ((orientation & 2) != 0)
				texel.X = 1 - texel.X;
			if ((orientation & 4) != 0)
				texel.Y = 1 - texel.Y;
			surface.SetUV(texel);
			surface.AddVertex(corner + right * uv.X + down * uv.Y);
		}
	}
}
