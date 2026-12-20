using Godot;

public partial class Bear : Node3D
{
	private const float WalkSpeed = 1.3f;
	private const string WalkAnimation = "animation_Walk";
	private const string RearUpAnimation = "animation_RearUp";
	private MeshInstance3D _mesh;
	private AnimationPlayer _animations;
	private float _turnSpeed;

	public override void _Ready()
	{
		var model = GetNode<Node3D>("Model");
		_turnSpeed = WalkSpeed * model.Scale.Z / model.Position.Length();
		_mesh = model.GetNode<MeshInstance3D>("BearRig/Skeleton3D/BearMesh");
		_animations = model.GetNode<AnimationPlayer>("AnimationPlayer");
		_animations.PlaybackDefaultBlendTime = 0.15;
		_animations.Play(WalkAnimation);
	}

	public bool Hits(Vector3 rayOrigin, Vector3 rayEnd)
	{
		var start = _mesh.ToLocal(rayOrigin);
		var end = _mesh.ToLocal(rayEnd);
		var bounds = _mesh.GetAabb();
		if (!bounds.Grow(bounds.Size.Y).IntersectsSegment(start, end))
			return false;

		using var pose = _mesh.BakeMeshFromCurrentSkeletonPose();
		using var triangles = pose.GenerateTriangleMesh();
		using var hit = triangles.IntersectSegment(start, end);
		return hit.Count > 0;
	}

	public void RearUp()
	{
		if (_animations.CurrentAnimation == RearUpAnimation)
			return;

		_animations.Play(RearUpAnimation);
		_animations.Queue(WalkAnimation);
	}

	public override void _Process(double delta)
	{
		if (_animations.CurrentAnimation == WalkAnimation)
			RotateY(_turnSpeed * (float)delta);
	}
}
