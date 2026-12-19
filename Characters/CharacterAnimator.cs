using Godot;

public partial class CharacterAnimator : Node3D
{
	public enum Locomotion { Idle, Walk, Run }
	public enum UpperBodyAction { None, Swing, Chop, SwingCombo }

	private const double PoseInterval = 1.0 / 24;
	private const float MovementBlendStep = (float)(PoseInterval / 0.16);
	private const float ActionBlendStep = (float)(PoseInterval / 0.1);

	private static readonly StringName GaitPosition = "parameters/Gait/blend_position";
	private static readonly StringName LegsGaitPosition = "parameters/LegsGait/blend_position";
	private static readonly StringName UpperMovementAmount = "parameters/UpperMovement/blend_amount";
	private static readonly StringName LowerMovementAmount = "parameters/LowerMovement/blend_amount";
	private static readonly StringName ActionAmount = "parameters/ActionBlend/blend_amount";
	private static readonly StringName ActionPosition = "parameters/Action/current_position";
	private static readonly StringName ActionRequest = "parameters/Action/transition_request";

	private AnimationTree _tree;
	private AnimationPlayer _player;
	private double _poseTime;
	private float _movement;
	private float _gait;
	private float _action;
	private Animation _clip;
	private bool _startAction;

	[Export] public Shader BodyShader { get; set; }

	public Locomotion Movement { get; set; }
	public UpperBodyAction CurrentAction { get; private set; }
	public Node3D ToolGrip { get; private set; }

	public override void _Ready()
	{
		ApplyBodyMaterial();
		_tree = GetNode<AnimationTree>("AnimationTree");
		_player = GetNode<AnimationPlayer>("Model/AnimationPlayer");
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

	public void PlayAction(UpperBodyAction action)
	{
		if (action == CurrentAction)
			return;

		CurrentAction = action;
		_startAction = action != UpperBodyAction.None;
	}

	public void StopAction() => PlayAction(UpperBodyAction.None);

	public override void _Process(double delta)
	{
		_poseTime += delta;
		while (_poseTime >= PoseInterval)
		{
			_poseTime -= PoseInterval;
			AdvancePose();
		}
	}

	private void AdvancePose()
	{
		if (_startAction)
		{
			_clip = _player.GetAnimation($"animation_{CurrentAction}");
			_tree.Set(ActionRequest, CurrentAction.ToString());
			_startAction = false;
		}

		BlendMovement();
		Blend(ActionAmount, ref _action, CurrentAction == UpperBodyAction.None ? 0 : 1, ActionBlendStep);
		_tree.Advance(PoseInterval);

		if (CurrentAction != UpperBodyAction.None && _clip.LoopMode == Animation.LoopModeEnum.None &&
		    _tree.Get(ActionPosition).AsSingle() >= _clip.Length)
			StopAction();
	}

	private void BlendMovement()
	{
		var moving = Movement != Locomotion.Idle;
		var run = Movement == Locomotion.Run ? 1f : 0f;
		if (moving)
			Blend(GaitPosition, ref _gait, run, _movement == 0 ? 1 : MovementBlendStep, LegsGaitPosition);

		Blend(UpperMovementAmount, ref _movement, moving ? 1 : 0, MovementBlendStep, LowerMovementAmount);
	}

	private void Blend(StringName parameter, ref float value, float target, float step, StringName pairedParameter = null)
	{
		if (value == target)
			return;

		value = Mathf.MoveToward(value, target, step);
		_tree.Set(parameter, value);
		if (pairedParameter is not null)
			_tree.Set(pairedParameter, value);
	}
}
