using System.Collections.Generic;
using Godot;

[Tool]
public partial class BearCave : GeneratedMeshInstance3D
{
	private static readonly Aabb Opening = new(new Vector3(-1.5f, 0, -1.5f), new Vector3(3, 4, 3));

	public Vector3 ArrivalPosition => Position + new Vector3(3, 0, 3);

	public bool HitsOpening(Vector3 start, Vector3 end)
	{
		start -= Position;
		end -= Position;
		if (!Opening.IntersectsSegment(start, end))
			return false;

		using var roofHit = Mesh.GenerateTriangleMesh().IntersectSegment(start, end);
		return roofHit.Count == 0;
	}

	private static readonly (int X, int Z, int Ceiling, int Top)[] Overhang =
	[
		( 0, -2, 3, 6), ( 1, -2, 2, 5),
		(-1, -1, 4, 6), ( 0, -1, 4, 5), ( 1, -1, 3, 5), ( 2, -1, 2, 4),
		(-2,  0, 3, 6), (-1,  0, 4, 5), ( 0,  0, 4, 5),
		(-2,  1, 2, 5), (-1,  1, 3, 5),
		(-1,  2, 2, 4)
	];

	public IEnumerable<Vector2I> OccupiedCells()
	{
		var origin = new Vector2I(Mathf.RoundToInt(Position.X), Mathf.RoundToInt(Position.Z));
		foreach (var column in Overhang)
			yield return origin + new Vector2I(column.X, column.Z);
		yield return origin + Vector2I.Right;
		yield return origin + Vector2I.Down;
	}

	public override void _Ready()
	{
		var blocks = new HashSet<Vector3I>();
		foreach (var column in Overhang)
		for (var y = column.Ceiling; y < column.Top; y++)
			blocks.Add(new Vector3I(column.X, y, column.Z));

		Mesh = TerrainGeometry.CreateStoneMesh(blocks);
	}
}
