using Godot;

public partial class CharacterAnimator : Node3D
{
	public enum Locomotion { Idle, Walk, Run }

	private const double PoseInterval = 1.0 / 24;
	private const float MovementBlendStep = (float)(PoseInterval / 0.16);

	private static readonly StringName GaitPosition = "parameters/Gait/blend_position";
	private static readonly StringName MovementAmount = "parameters/Movement/blend_amount";

	private AnimationTree _tree;
	private double _poseTime;
	private float _movement;
	private float _gait;

	[Export] public Shader BodyShader { get; set; }

	public Locomotion Movement { get; set; }
	public Node3D ToolGrip { get; private set; }

	public override void _Ready()
	{
		ApplyBodyMaterial();
		_tree = GetNode<AnimationTree>("AnimationTree");
		ToolGrip = GetNode<BoneAttachment3D>("ToolGrip");
		_tree.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
		_tree.Active = true;
		_tree.Advance(0);
	}

	private void ApplyBodyMaterial()
	{
		var body = GetNode<MeshInstance3D>("Model/Humanoid/Skeleton3D/HumanoidMesh");
		var imported = (BaseMaterial3D)body.GetActiveMaterial(0);
		var material = new ShaderMaterial { Shader = BodyShader };
		material.SetShaderParameter("body_texture", imported.AlbedoTexture);

		body.MaterialOverride = material;
	}

	public override void _Process(double delta)
	{
		_poseTime += delta;
		while (_poseTime >= PoseInterval)
		{
			_poseTime -= PoseInterval;
			BlendMovement();
			_tree.Advance(PoseInterval);
		}
	}

	private void BlendMovement()
	{
		var moving = Movement != Locomotion.Idle;
		var run = Movement == Locomotion.Run ? 1f : 0f;
		if (moving)
			Blend(GaitPosition, ref _gait, run, _movement == 0 ? 1 : MovementBlendStep);

		Blend(MovementAmount, ref _movement, moving ? 1 : 0, MovementBlendStep);
	}

	private void Blend(StringName parameter, ref float value, float target, float step)
	{
		if (value == target)
			return;

		value = Mathf.MoveToward(value, target, step);
		_tree.Set(parameter, value);
	}
}
