using System;
using System.Linq;
using Godot;
using Idle.Simulation;
using Idle.Simulation.State;

public partial class Main : Node3D
{
	private readonly GameSimulation _simulation = new();
	private InventoryView _inventory;
	private StatusView _status;

	[Export] public PackedScene BeeScene { get; set; }

	public override void _Ready()
	{
		_inventory = GetNode<InventoryView>("Inventory");
		_status = GetNode<StatusView>("Status");
		var player = GetNode<CharacterController>("Player");
		var island = GetNode<Island>("Island");
		var cave = GetNode<Island>("BearCaveInterior");

		foreach (var state in _simulation.CombatTargets.OfType<BeeState>())
		{
			var bee = BeeScene.Instantiate<Bee>();
			bee.State = state;
			island.AddChild(bee, forceReadableName: true);
		}

		player.ActivityStopRequested += _simulation.StopActivity;
		player.SkillReached += _simulation.StartSkilling;
		player.CombatTargetReached += _simulation.StartCombat;
		player.DoorwayClicked += () => player.TravelTo(player.Terrain == island ? cave : island);
		_simulation.ActivityChanged += player.GetNode<CharacterAnimator>("Character").PlayActivity;
		_simulation.ActivityChanged += _ => _status.Refresh(_simulation.Player);
		_status.Refresh(_simulation.Player);
	}

#if TOOLS
	public override void _ShortcutInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Keycode: Key.R, Pressed: true, Echo: false } key ||
			key.GetModifiersMask() != KeyModifierMask.MaskMeta)
			return;

		if (!int.TryParse(OS.GetEnvironment("IDLE_REFRESH_EXIT_CODE"), out var refreshExitCode))
			return;

		GetViewport().SetInputAsHandled();
		GetTree().Quit(refreshExitCode);
	}
#endif

	public override void _Process(double delta)
	{
		var result = _simulation.Advance(TimeSpan.FromSeconds(delta));
		if (result.SkillActionsCompleted > 0)
			_status.Refresh(_simulation.Player);
		_inventory.Refresh(_simulation.Player.Inventory);
	}
}
