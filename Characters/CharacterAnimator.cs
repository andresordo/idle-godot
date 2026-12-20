using Godot;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class CharacterAnimator : Node3D
{
	public enum Locomotion { Idle, Walk, Run }
	private enum Clip { Idle, Gait, Chop, Fish, Punch }

	private const double PoseInterval = 1.0 / 24;
	private const float GaitBlendStep = 0.25f;
	private const int PosesPerRunStep = 7;
	private const int PushOffPose = 2;
	private const int LeftHookPose = 4;
	private const int RightHookPose = 22;

	private static readonly StringName GaitPosition = "parameters/Gait/blend_position";
	private static readonly StringName ActivityRequest = "parameters/Activity/transition_request";
	private static readonly StringName PunchPosition = "parameters/Punch/current_position";

	private AnimationTree _tree;
	private Sprite3D _runWisp;
	private BoneAttachment3D _punchArm;
	private Sprite3D _punchWisp;
	private Node3D _axe;
	private Node3D _fishingRod;
	private int _runPose;
	private Clip _activityClip;
	private Clip _requestedClip;
	private double _poseTime;
	private float _gait;

	[Export] public Shader BodyShader { get; set; }
	[Export] public Shader OutlineShader { get; set; }
	[Export] public Texture2D BodyTexture { get; set; }
	[Export] public MeshInstance3D HeadDetails { get; set; }

	public Locomotion Movement { get; set; }

	public override void _Ready()
	{
		ApplyBodyMaterial();
		_tree = GetNode<AnimationTree>("AnimationTree");
		_runWisp = GetNode<Sprite3D>("RunWisp");
		_punchArm = GetNode<BoneAttachment3D>("PunchArm");
		_punchWisp = _punchArm.GetNode<Sprite3D>("PunchWisp");
		var toolGrip = GetNode<BoneAttachment3D>("ToolGrip");
		_axe = toolGrip.GetNode<Node3D>("Axe");
		_fishingRod = toolGrip.GetNode<Node3D>("FishingRod");
		_tree.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
		_tree.Active = true;
		_tree.Advance(0);
	}

	public void PlayActivity(Activity activity)
	{
		_activityClip = activity switch
		{
			Activity.Combat combat when combat.ActionId == CombatActions.Punch.Id => Clip.Punch,
			Activity.Skilling skill when skill.ActionId == SkillActions.ChopNormalTree.Id => Clip.Chop,
			Activity.Skilling skill when skill.ActionId == SkillActions.FishPond.Id => Clip.Fish,
			_ => Clip.Idle
		};
		if (_activityClip != Clip.Idle && _activityClip == _requestedClip)
			_tree.Set(ActivityRequest, _activityClip.ToString());
	}

	private void UpdateActivity()
	{
		var activity = Movement == Locomotion.Idle ? _activityClip : Clip.Gait;
		if (activity == Clip.Gait)
		{
			var target = Movement == Locomotion.Run ? 1f : 0f;
			var gait = _requestedClip == Clip.Gait
				? Mathf.MoveToward(_gait, target, GaitBlendStep)
				: target;
			if (gait != _gait)
			{
				_gait = gait;
				_tree.Set(GaitPosition, gait);
			}
		}

		if (activity == _requestedClip)
			return;

		_axe.Visible = activity == Clip.Chop;
		_fishingRod.Visible = activity == Clip.Fish;

		var stopping = _requestedClip == Clip.Gait && activity == Clip.Idle;
		_tree.Set(ActivityRequest, stopping ? "Stop" : activity.ToString());
		_requestedClip = activity;
	}

	private void ApplyBodyMaterial()
	{
		var body = GetNode<MeshInstance3D>("Model/Humanoid/Skeleton3D/HumanoidMesh");
		var imported = (BaseMaterial3D)body.GetActiveMaterial(0);
		var material = new ShaderMaterial { Shader = BodyShader, NextPass = CreateOutline() };
		material.SetShaderParameter("body_texture", BodyTexture ?? imported.AlbedoTexture);

		body.MaterialOverride = material;
		if (HeadDetails != null)
			HeadDetails.MaterialOverride = material;
	}

	private Material CreateOutline()
	{
		if (OutlineShader == null)
			return null;

		const int directionCount = 8;
		const float radiusPixels = 1.04f;
		Material outline = null;
		for (var i = 0; i < directionCount; i++)
		{
			var direction = Vector2.FromAngle(i * Mathf.Tau / directionCount);
			var pass = new ShaderMaterial { Shader = OutlineShader, NextPass = outline };
			pass.SetShaderParameter("pixel_offset", direction * radiusPixels);
			outline = pass;
		}
		return outline;
	}

	public override void _Process(double delta)
	{
		_poseTime += delta;
		while (_poseTime >= PoseInterval)
		{
			_poseTime -= PoseInterval;
			UpdateActivity();
			_tree.Advance(PoseInterval);
			UpdateRunWisp();
			UpdatePunchWisp();
		}
	}

	private void UpdatePunchWisp()
	{
		if (_requestedClip != Clip.Punch)
		{
			_punchWisp.Hide();
			return;
		}

		var pose = Mathf.RoundToInt(_tree.Get(PunchPosition).AsDouble() / PoseInterval);
		var right = pose >= RightHookPose - 1;
		var contact = right ? RightHookPose : LeftHookPose;
		var frame = pose - contact + 1;
		_punchWisp.Visible = frame >= 0 && frame < _punchWisp.Hframes;
		if (!_punchWisp.Visible)
			return;

		if (frame == 0)
		{
			_punchArm.BoneName = right ? "Forearm_R" : "Forearm_L";
			_punchWisp.Position = new Vector3(right ? -0.11f : 0.11f, 0.10f, 0);
		}
		_punchWisp.Frame = frame;
	}

	private void UpdateRunWisp()
	{
		if (_runWisp.Visible)
		{
			if (_runWisp.Frame + 1 == _runWisp.Hframes)
				_runWisp.Hide();
			else
			{
				_runWisp.Frame++;
				_runWisp.GlobalPosition += Vector3.Up * 0.02f;
			}
		}

		if (Movement != Locomotion.Run)
		{
			_runPose = 0;
			return;
		}

		if (_runPose % PosesPerRunStep == PushOffPose)
		{
			var rightFoot = _runPose < PosesPerRunStep;
			var offset = new Vector3(rightFoot ? -0.125f : 0.125f, 0.08f, -0.36f);
			_runWisp.GlobalTransform = new Transform3D(GlobalBasis, ToGlobal(offset));
			_runWisp.FlipH = rightFoot;
			_runWisp.Frame = 0;
			_runWisp.Show();
		}
		_runPose = (_runPose + 1) % (2 * PosesPerRunStep);
	}
}
