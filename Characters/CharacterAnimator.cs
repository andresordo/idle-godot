using Godot;

public partial class CharacterAnimator : Node3D
{
	public enum Locomotion { Idle, Walk, Run }
	public enum UpperBodyAction { None, Swing, Chop, SwingCombo }

	private const float MovementBlendTime = 0.16f;
	private const float ActionBlendTime = 0.1f;

	private static readonly StringName GaitPosition = "parameters/Gait/blend_position";
	private static readonly StringName MovementAmount = "parameters/Movement/blend_amount";
	private static readonly StringName StanceAmount = "parameters/Stance/blend_amount";
	private static readonly StringName UpperBodyAmount = "parameters/UpperBody/blend_amount";
	private static readonly StringName ActionPosition = "parameters/Action/current_position";
	private static readonly StringName ActionRequest = "parameters/Action/transition_request";

	private AnimationTree _tree;
	private AnimationPlayer _player;
	private float _movement;
	private float _gait;
	private float _stance;
	private float _upperBody;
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
		ToolGrip = GetNode<Node3D>("Model/Body/Chest/Arm_R/ToolGrip");
		_tree.Active = true;
	}

	private void ApplyBodyMaterial()
	{
		var meshes = GetNode("Model").FindChildren("*", "MeshInstance3D");
		var firstMesh = (MeshInstance3D)meshes[0];
		var imported = (BaseMaterial3D)firstMesh.GetActiveMaterial(0);
		var material = new ShaderMaterial { Shader = BodyShader };
		material.SetShaderParameter("body_texture", imported.AlbedoTexture);

		foreach (MeshInstance3D mesh in meshes)
			mesh.MaterialOverride = material;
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
		UpdateAction();
		BlendMovement((float)delta);
		BlendAction((float)delta);
	}

	private void UpdateAction()
	{
		if (CurrentAction == UpperBodyAction.None)
			return;

		if (_startAction)
		{
			_clip = _player.GetAnimation($"animation_{CurrentAction}");
			_tree.Set(ActionRequest, CurrentAction.ToString());
			_startAction = false;
		}
		else if (_clip.LoopMode == Animation.LoopModeEnum.None &&
		         _tree.Get(ActionPosition).AsDouble() >= _clip.Length)
		{
			StopAction();
		}
	}

	private void BlendMovement(float step)
	{
		var moving = Movement != Locomotion.Idle;
		var run = Movement == Locomotion.Run ? 1f : 0f;
		if (moving)
			Blend(GaitPosition, ref _gait, run, _movement == 0 ? 1 : step / MovementBlendTime);

		Blend(MovementAmount, ref _movement, moving ? 1 : 0, step / MovementBlendTime);
	}

	private void BlendAction(float step)
	{
		var combatStance = CurrentAction is UpperBodyAction.Swing or UpperBodyAction.SwingCombo;
		Blend(StanceAmount, ref _stance, combatStance ? 1 : 0, step / MovementBlendTime);
		Blend(UpperBodyAmount, ref _upperBody, CurrentAction == UpperBodyAction.None ? 0 : 1, step / ActionBlendTime);
	}

	private void Blend(StringName parameter, ref float value, float target, float step)
	{
		if (value == target)
			return;

		value = Mathf.MoveToward(value, target, step);
		_tree.Set(parameter, value);
	}
}
