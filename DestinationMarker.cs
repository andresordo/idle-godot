using Godot;

public partial class DestinationMarker : Node3D
{
	private const float HoverHeight = 0.1f;
	private const float BobAmplitude = 0.04f;
	private const float BobPeriod = 1.4f;
	private static readonly Vector2I[] Sides = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];

	private readonly ImmediateMesh _borderMesh = new();
	private MeshInstance3D _arrow;
	private MeshInstance3D _border;
	private Vector2I? _borderTarget;
	private float _phase;

	[Export] public CharacterController Player { get; set; }

	public override void _Ready()
	{
		_arrow = GetNode<MeshInstance3D>("Arrow");
		var material = (BaseMaterial3D)_arrow.Mesh.SurfaceGetMaterial(0).Duplicate();
		material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
		_arrow.MaterialOverride = material;

		_border = GetNode<MeshInstance3D>("Border");
		_border.Mesh = _borderMesh;
	}

	public override void _Process(double delta)
	{
		if (Player.Destination is not { } destination)
		{
			if (Visible)
			{
				_phase = 0;
				_borderTarget = null;
				Hide();
			}
			return;
		}

		_phase = (_phase + Mathf.Tau * (float)delta / BobPeriod) % Mathf.Tau;
		var lift = HoverHeight + BobAmplitude * Mathf.Sin(_phase);
		_arrow.Position = destination.Position + Vector3.Up * lift;

		if (_borderTarget != destination.Target)
			UpdateBorder(destination.Target);

		if (!Visible)
			Show();
	}

	private void UpdateBorder(Vector2I target)
	{
		_borderTarget = target;
		var map = Player.Terrain.Map;
		var block = map.GetCell(target);
		_border.Position = new Vector3(target.X, block.SurfaceHeight, target.Y);

		_borderMesh.ClearSurfaces();
		_borderMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
		AddFace(Vector3.Up, 1);
		foreach (var side in Sides)
		{
			var neighbor = map.GetCell(target + side);
			var bottom = block.Height - 1f;
			if (neighbor.Material != TerrainMaterial.Empty)
				bottom = Mathf.Max(bottom, neighbor.SurfaceHeight);
			if (bottom < block.SurfaceHeight)
				AddFace(new Vector3(side.X, 0, side.Y), block.SurfaceHeight - bottom);
		}
		_borderMesh.SurfaceEnd();
	}

	private void AddFace(Vector3 normal, float height)
	{
		var isTop = normal == Vector3.Up;
		var right = isTop ? Vector3.Right : Vector3.Up.Cross(normal);
		var down = right.Cross(normal);
		var corner = ((isTop ? Vector3.Forward : normal) - right) * 0.5f;
		var size = new Vector2(1, height);
		_borderMesh.SurfaceSetNormal(normal);
		_borderMesh.SurfaceSetUV2(size);

		void Vertex(Vector2 uv)
		{
			_borderMesh.SurfaceSetUV(uv);
			_borderMesh.SurfaceAddVertex(corner + right * uv.X + down * uv.Y);
		}

		Vertex(Vector2.Zero);
		Vertex(Vector2.Right);
		Vertex(size);
		Vertex(Vector2.Zero);
		Vertex(size);
		Vertex(Vector2.Down * height);
	}
}
