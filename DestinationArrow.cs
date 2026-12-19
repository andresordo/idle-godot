using Godot;

public partial class DestinationArrow : MeshInstance3D
{
	private const float HoverHeight = 0.1f;
	private const float BobAmplitude = 0.04f;
	private const float BobPeriod = 1.4f;

	private float _phase;

	[Export] public CharacterController Player { get; set; }

	public override void _Ready()
	{
		var material = (BaseMaterial3D)Mesh.SurfaceGetMaterial(0).Duplicate();
		material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
		MaterialOverride = material;
	}

	public override void _Process(double delta)
	{
		if (Player.GlobalDestination is not { } destination)
		{
			if (Visible)
			{
				_phase = 0;
				Hide();
			}
			return;
		}

		_phase = (_phase + Mathf.Tau * (float)delta / BobPeriod) % Mathf.Tau;
		var lift = HoverHeight + BobAmplitude * Mathf.Sin(_phase);
		GlobalPosition = destination + Vector3.Up * lift;
		if (!Visible)
			Show();
	}
}
