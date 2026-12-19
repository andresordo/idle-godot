#if TOOLS
using Godot;
using Array = Godot.Collections.Array;
using Track = Godot.Animation.TrackType;

[Tool]
public partial class CharacterImport : EditorScenePostImport
{
	private const float BendLength = 5f / 16f;
	private const int DegreesPerShape = 24;
	private const int FramesPerSecond = 30;
	private const int Cycle = 16;

	private static readonly int[] Thigh = [-37, -25, -14, 5, 27, 41, 48, 47, 37, 22, 2, -22, -43, -55, -54, -46];
	private static readonly int[] Knee = [7, 17, 27, 21, 12, 10, 17, 29, 39, 45, 48, 46, 40, 30, 17, 8];
	private static readonly float[] LegLift = [0, 0, 0, 0, 0, 0, 0, 0, 0.2f, 0.7f, 1.15f, 1.15f, 0.7f, 0.2f, 0, 0];
	private static readonly int[] Shoulder = [44, 36, 22, 4, -15, -32, -44, -51, -52, -44, -30, -12, 6, 23, 36, 44];
	private static readonly int[] Elbow = [26, 24, 26, 29, 33, 37, 40, 42, 42, 40, 37, 34, 32, 30, 28, 27];
	private static readonly float[] HipHeight = [10.81f, 10.65f, 11.18f, 11.34f, 11.72f, 11.88f, 11.65f, 11.21f];

	public override GodotObject _PostImport(Node scene)
	{
		var player = scene.GetNode<AnimationPlayer>("AnimationPlayer");
		var run = player.GetAnimation("animation_Run");
		run.Clear();
		run.Length = (float)Cycle / FramesPerSecond;
		run.LoopMode = Animation.LoopModeEnum.Linear;

		var body = AddTrack(run, Track.Position3D, "Body");
		var chest = AddTrack(run, Track.Rotation3D, "Body/Chest");
		var head = AddTrack(run, Track.Rotation3D, "Body/Chest/HeadControl");
		for (var frame = 0; frame <= Cycle; frame++)
		{
			var time = (double)frame / FramesPerSecond;
			var twist = Mathf.Cos(Mathf.Tau * (frame + 0.5f) / Cycle);
			run.PositionTrackInsertKey(body, time, new Vector3(-0.012f * twist, HipHeight[frame % HipHeight.Length] / 16f, 0));
			run.RotationTrackInsertKey(chest, time, Quaternion.FromEuler(new Vector3(9, -7 * twist, 2 * twist) * Mathf.Pi / 180));
			run.RotationTrackInsertKey(head, time, Quaternion.FromEuler(new Vector3(-7, 6 * twist, -1.5f * twist) * Mathf.Pi / 180));
		}

		AddLimb(scene, player, "Body/Leg_R", 0, arm: false);
		AddLimb(scene, player, "Body/Leg_L", Cycle / 2, arm: false);
		AddLimb(scene, player, "Body/Chest/Arm_R", 0, arm: true);
		AddLimb(scene, player, "Body/Chest/Arm_L", Cycle / 2, arm: true);
		return scene;
	}

	private static void AddLimb(Node scene, AnimationPlayer player, string path, int phase, bool arm)
	{
		var joint = scene.GetNode<Node3D>(path);
		var limb = joint.GetChild<MeshInstance3D>(0);
		var direction = arm ? -1 : 1;
		var mesh = CreateLimb(limb.Mesh, direction);
		limb.Mesh = mesh;

		var run = player.GetAnimation("animation_Run");
		var reset = player.GetAnimation("RESET");
		var rotation = AddTrack(run, Track.Rotation3D, path);
		var lift = arm ? -1 : AddTrack(run, Track.Position3D, path);
		var weights = new int[mesh.GetBlendShapeCount()];
		for (var shape = 0; shape < weights.Length; shape++)
		{
			var target = $"{path}/{limb.Name}:{mesh.GetBlendShapeName(shape)}";
			weights[shape] = AddTrack(run, Track.BlendShape, target);
			reset.BlendShapeTrackInsertKey(AddTrack(reset, Track.BlendShape, target), 0, 0);
		}

		var grip = joint.GetNodeOrNull<Node3D>("ToolGrip");
		var gripPosition = grip == null ? -1 : AddTrack(run, Track.Position3D, $"{path}/ToolGrip");
		var gripRotation = grip == null ? -1 : AddTrack(run, Track.Rotation3D, $"{path}/ToolGrip");
		for (var frame = 0; frame <= Cycle; frame++)
		{
			var time = (double)frame / FramesPerSecond;
			var index = (frame + phase) % Cycle;
			var angle = arm ? Shoulder[index] : Thigh[index];
			var bend = arm ? Elbow[index] : Knee[index];
			run.RotationTrackInsertKey(rotation, time, new Quaternion(Vector3.Right, Mathf.DegToRad(angle)));
			if (!arm)
				run.PositionTrackInsertKey(lift, time, joint.Position + Vector3.Up * (LegLift[index] / 16f));
			for (var shape = 0; shape < weights.Length; shape++)
			{
				var distance = Mathf.Abs((float)bend / DegreesPerShape - (shape + 1));
				run.BlendShapeTrackInsertKey(weights[shape], time, Mathf.Max(0, 1 - distance));
			}

			if (grip != null)
			{
				var point = Bend(grip.Position - limb.Position, Mathf.DegToRad(direction * bend), out var turn);
				run.PositionTrackInsertKey(gripPosition, time, limb.Position + point);
				run.RotationTrackInsertKey(gripRotation, time, turn * grip.Quaternion);
			}
		}
	}

	private static int AddTrack(Animation clip, Track type, string path)
	{
		var track = clip.AddTrack(type);
		clip.TrackSetPath(track, path);
		return track;
	}

	private static ArrayMesh CreateLimb(Mesh original, int direction)
	{
		var box = new BoxMesh { Size = original.GetAabb().Size, SubdivideHeight = 21 };
		var arrays = box.SurfaceGetArrays(0);
		var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
		arrays[(int)Mesh.ArrayType.Tangent] = default;
		arrays[(int)Mesh.ArrayType.TexUV] = MapTexture(original, points, normals);

		var mesh = new ArrayMesh { BlendShapeMode = Mesh.BlendShapeMode.Normalized };
		var shapes = new Godot.Collections.Array<Array>();
		for (var degrees = DegreesPerShape; degrees <= 48; degrees += DegreesPerShape)
		{
			mesh.AddBlendShape($"Bend{degrees}");
			var vertices = new Vector3[points.Length];
			var directions = new Vector3[points.Length];
			for (var i = 0; i < points.Length; i++)
			{
				vertices[i] = Bend(points[i], Mathf.DegToRad(direction * degrees), out var rotation);
				directions[i] = rotation * normals[i];
			}

			var shape = new Array();
			shape.Resize((int)Mesh.ArrayType.Max);
			shape[(int)Mesh.ArrayType.Vertex] = vertices;
			shape[(int)Mesh.ArrayType.Normal] = directions;
			shapes.Add(shape);
		}
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, shapes);
		mesh.SurfaceSetMaterial(0, original.SurfaceGetMaterial(0));
		return mesh;
	}

	private static Vector3 Bend(Vector3 point, float angle, out Quaternion rotation)
	{
		if (angle == 0)
		{
			rotation = Quaternion.Identity;
			return point;
		}

		var start = BendLength * 0.5f;
		var arcLength = Mathf.Clamp(start - point.Y, 0, BendLength);
		var turn = angle * arcLength / BendLength;
		rotation = new Quaternion(Vector3.Right, turn);
		var radius = BendLength / angle;
		var center = new Vector3(0, start - radius * Mathf.Sin(turn), radius * (Mathf.Cos(turn) - 1));
		return center + rotation * new Vector3(point.X, point.Y - start + arcLength, point.Z);
	}

	private static Vector2[] MapTexture(Mesh original, Vector3[] points, Vector3[] normals)
	{
		var arrays = original.SurfaceGetArrays(0);
		var corners = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		var faces = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
		var uv = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
		var mapped = new Vector2[points.Length];
		for (var i = 0; i < points.Length; i++)
		{
			for (var j = 0; j < corners.Length; j++)
			{
				if (normals[i].Dot(faces[j]) < 0.99f || corners[j].X * points[i].X < 0 || corners[j].Z * points[i].Z < 0)
					continue;

				var weight = normals[i].Y == 0 ? 0.5f + points[i].Y / (2 * corners[j].Y) : 1;
				mapped[i] += uv[j] * weight;
			}
		}
		return mapped;
	}
}
#endif
