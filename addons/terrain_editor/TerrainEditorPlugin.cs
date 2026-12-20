#if TOOLS
using System;
using System.Collections.Generic;
using Godot;
using TerrainStacks = Godot.Collections.Dictionary<Godot.Vector2I, string>;

[Tool]
public partial class TerrainEditorPlugin : EditorPlugin
{
	private const CustomControlContainer Menu = CustomControlContainer.SpatialEditorMenu;
	private const CustomControlContainer Sidebar = CustomControlContainer.SpatialEditorSideLeft;
	private static readonly Vector3[] Corners = [Vector3.Zero, Vector3.Right, Vector3.Right + Vector3.Back, Vector3.Back];
	private TerrainEditorPanel _panel;
	private Button _editButton;
	private Island _island;
	private Camera3D _camera;
	private Control _overlay;
	private Vector2I? _hover;
	private Vector2? _pinnedCursor;
	private Mesh _hoverMesh;
	private TerrainMap _strokeMap;
	private TriangleMesh _strokeSurface;
	private TerrainStacks _before;
	private TerrainStacks _after;
	private Vector2I? _lastCell;
	private readonly HashSet<Vector2I> _visited = [];

	public override void _EnterTree()
	{
		_panel = new TerrainEditorPanel { Visible = false };
		_editButton = new Button
		{
			Visible = false,
			ToggleMode = true,
			Flat = true,
			Text = "Edit Terrain",
			TooltipText = "Toggle terrain painting in the 3D viewport"
		};
		AddControlToContainer(Menu, _editButton);
		_editButton.Icon = _editButton.GetThemeIcon("GridMap", "EditorIcons");
		_editButton.Connect(BaseButton.SignalName.Toggled, new Callable(this, MethodName.ToggleEditing));
		AddControlToContainer(Sidebar, _panel);
		_panel.SettingsChanged += OnSettingsChanged;
		SetProcess(false);
	}

	public override void _ExitTree()
	{
		FinishStroke();
		_panel.SettingsChanged -= OnSettingsChanged;
		RemoveControlFromContainer(Menu, _editButton);
		RemoveControlFromContainer(Sidebar, _panel);
		_editButton.QueueFree();
		_panel.QueueFree();
	}

	public override bool _Handles(GodotObject @object) => @object is Island;

	public override void _Edit(GodotObject @object)
	{
		FinishStroke();
		_island = @object as Island;
		SetHover(null);
		UpdateAvailability();
	}

	public override void _MakeVisible(bool visible)
	{
		_editButton.Visible = visible;
		if (!visible)
			_editButton.ButtonPressed = false;
		SetProcess(visible);
		OnSettingsChanged();
	}

	private void UpdateAvailability()
	{
		var unavailable = !IsInstanceValid(_island) || _island.Map is not { IsValid: true };
		if (_editButton.Disabled == unavailable)
			return;

		_editButton.Disabled = unavailable;
		_editButton.TooltipText = unavailable
			? "Assign a valid terrain map to the island to start painting"
			: "Toggle terrain painting in the 3D viewport";
		if (unavailable)
			_editButton.ButtonPressed = false;
	}

	private void ToggleEditing(bool enabled)
	{
		_editButton.Text = enabled ? "Finish Editing" : "Edit Terrain";
		OnSettingsChanged();
	}

	private void OnSettingsChanged()
	{
		FinishStroke();
		_panel.Visible = _editButton.Visible && _editButton.ButtonPressed;
		SetHover(null);
	}

	public override void _ApplyChanges() => FinishStroke();

	public override void _Process(double delta)
	{
		UpdateAvailability();
		if (_strokeMap != null && (!Input.IsMouseButtonPressed(MouseButton.Left) || _strokeMap != _island.Map))
			FinishStroke();
		if (_hover.HasValue && (!IsInstanceValid(_island) || _island.Mesh != _hoverMesh
			|| IsInstanceValid(_overlay) && !IsPointerInside(_overlay)))
			SetHover(null);
	}

	public override int _Forward3DGuiInput(Camera3D camera, InputEvent @event)
	{
		if (!_panel.Visible || !IsInstanceValid(_island) || _island.Map is not { IsValid: true } map)
			return (int)AfterGuiInput.Pass;

		if (@event is InputEventKey { Pressed: true } key)
		{
			_pinnedCursor = null;
			FinishStroke();
			if (key.Keycode != Key.Escape)
				return (int)AfterGuiInput.Pass;
			_editButton.ButtonPressed = false;
			return (int)AfterGuiInput.Stop;
		}

		if (@event is not InputEventMouse mouse)
			return (int)AfterGuiInput.Pass;

		if (mouse.AltPressed || (mouse.ButtonMask & ~MouseButtonMask.Left) != 0
			|| mouse is InputEventMouseButton { ButtonIndex: not MouseButton.Left })
		{
			FinishStroke();
			SetHover(null);
			return (int)AfterGuiInput.Pass;
		}

		if (_camera != camera)
		{
			_overlay = null;
			_pinnedCursor = null;
		}
		_camera = camera;
		if (!mouse.ButtonMask.HasFlag(MouseButtonMask.Left))
			FinishStroke();

		var surface = _strokeMap == null ? _island.Mesh?.GenerateTriangleMesh() : _strokeSurface;
		if (_pinnedCursor is { } anchor && anchor.DistanceSquaredTo(mouse.Position) > 4)
			_pinnedCursor = null;
		var cell = _pinnedCursor.HasValue ? _hover : PickCell(camera, mouse.Position, surface);
		if (mouse is InputEventMouseButton { Pressed: true } && cell is { } selected)
		{
			if (_panel.Brush == TerrainBrush.AddChunk)
			{
				if (!map.Contains(selected))
					AddChunk(map, map.ChunkAt(selected));
			}
			else if (_panel.Brush == TerrainBrush.Pick)
				_panel.SelectMaterial(map.GetCell(selected).Material);
			else
			{
				_strokeMap = map;
				_strokeSurface = surface;
				_before = [];
				_after = [];
				if (_panel.Brush is TerrainBrush.Build or TerrainBrush.Erase)
					_pinnedCursor ??= mouse.Position;
			}
		}

		if (_strokeMap != null)
		{
			PaintTo(cell);
			if (_panel.Brush == TerrainBrush.Build)
				FinishStroke();
		}
		SetHover(cell);
		return mouse is InputEventMouseButton || _strokeMap != null ? (int)AfterGuiInput.Stop : (int)AfterGuiInput.Pass;
	}

	private Vector2I? PickCell(Camera3D camera, Vector2 cursor, TriangleMesh surface)
	{
		var inverse = _island.GlobalTransform.AffineInverse();
		var origin = inverse * camera.ProjectRayOrigin(cursor);
		var direction = (inverse.Basis * camera.ProjectRayNormal(cursor)).Normalized();
		using var hit = surface?.IntersectRay(origin, direction);
		Vector3 position;
		if (hit is { Count: > 0 })
			position = hit["position"].AsVector3() - hit["normal"].AsVector3() * 0.001f;
		else if (new Plane(Vector3.Up, 0).IntersectsRay(origin, direction) is { } empty)
			position = empty;
		else
			return null;

		var cell = new Vector2I(Mathf.RoundToInt(position.X), Mathf.RoundToInt(position.Z));
		return _panel.Brush == TerrainBrush.AddChunk || _island.Map.Contains(cell) ? cell : null;
	}

	private void AddChunk(TerrainMap map, Vector2I index)
	{
		var undo = GetUndoRedo();
		undo.CreateAction("Add terrain chunk", UndoRedo.MergeMode.Disable, _island);
		undo.AddDoMethod(map, TerrainMap.MethodName.AddChunk, index, TerrainChunk.CreateWater());
		undo.AddUndoMethod(map, TerrainMap.MethodName.RemoveChunk, index);
		undo.CommitAction();
	}

	private IEnumerable<Vector2I> BrushCells(TerrainMap map, Vector2I center)
	{
		var radius = _panel.Radius;
		for (var z = -radius; z <= radius; z++)
		for (var x = -radius; x <= radius; x++)
		{
			var cell = center + new Vector2I(x, z);
			if (map.Contains(cell))
				yield return cell;
		}
	}

	private void PaintTo(Vector2I? target)
	{
		var previous = _lastCell;
		_lastCell = target;
		if (target is not { } end || end == previous)
			return;

		var changes = new TerrainStacks();
		foreach (var center in Geometry2D.BresenhamLine(previous ?? end, end))
		foreach (var cell in BrushCells(_strokeMap, center))
		{
			if (!_visited.Add(cell))
				continue;

			var current = _strokeMap.GetCell(cell);
			var next = _panel.Brush switch
			{
				TerrainBrush.Paint when current.Material != TerrainMaterial.Empty => current with { Material = _panel.SelectedMaterial },
				TerrainBrush.Build when current.NextHeight <= TerrainMap.MaxHeight => new TerrainCell(_panel.SelectedMaterial, current.NextHeight),
				TerrainBrush.Erase when current.Height > 0 =>
					new TerrainCell(_strokeMap.GetLayer(cell, current, current.Height - 1), current.Height - 1),
				TerrainBrush.Erase => default,
				TerrainBrush.Raise when current.Material != TerrainMaterial.Empty && current.Height < TerrainMap.MaxHeight
					=> current with { Height = current.Height + 1 },
				TerrainBrush.Lower when current.Height > 0 => current with { Height = current.Height - 1 },
				_ => current
			};
			if (current == next)
				continue;

			var stack = _strokeMap.GetStack(cell);
			var replacement = TerrainMap.WithSurface(stack, next);
			_before.Add(cell, stack);
			_after.Add(cell, replacement);
			changes.Add(cell, replacement);
		}

		if (changes.Count > 0)
			_strokeMap.ApplyStroke(_before, changes);
	}

	private void FinishStroke()
	{
		if (_strokeMap == null)
			return;

		var map = _strokeMap;
		var before = _before;
		var after = _after;
		_strokeMap = null;
		_strokeSurface = null;
		_before = null;
		_after = null;
		_visited.Clear();
		_lastCell = null;

		if (after.Count == 0)
			return;

		var undo = GetUndoRedo();
		undo.CreateAction($"{_panel.Brush} terrain", UndoRedo.MergeMode.Disable, _island);
		undo.AddDoMethod(map, TerrainMap.MethodName.ApplyStroke, before, after);
		undo.AddUndoMethod(map, TerrainMap.MethodName.ApplyStroke, after, before);
		undo.CommitAction(execute: false);
	}

	private void SetHover(Vector2I? cell)
	{
		if (!cell.HasValue)
			_pinnedCursor = null;
		_hover = cell;
		_hoverMesh = cell.HasValue ? _island.Mesh : null;
		_panel.SetHover(cell, cell.HasValue ? _island.Map : null);
		UpdateOverlays();
	}

	private static bool IsPointerInside(Control overlay) =>
		new Rect2(Vector2.Zero, overlay.Size).HasPoint(overlay.GetLocalMousePosition());

	public override void _Forward3DDrawOverViewport(Control overlay)
	{
		if (_hover is not { } center || !IsInstanceValid(_camera) || !IsInstanceValid(_island)
			|| _island.Map is not { IsValid: true } map || !IsPointerInside(overlay))
			return;

		_overlay = overlay;
		var top = new Vector2[5];
		if (_panel.Brush == TerrainBrush.AddChunk)
		{
			var origin = map.ChunkOrigin(map.ChunkAt(center));
			if (ProjectFace(origin, 0, top, TerrainChunk.Size))
				overlay.DrawPolyline(top, map.Contains(center) ? new Color("ff785e") : new Color("7bffbd"), 2.5f, true);
			return;
		}

		var bottom = new Vector2[5];
		foreach (var cell in BrushCells(map, center))
		{
			var surface = map.GetCell(cell);
			var build = _panel.Brush == TerrainBrush.Build;
			if (!build && surface.Material == TerrainMaterial.Empty)
				continue;

			var full = build && surface.NextHeight > TerrainMap.MaxHeight;
			var preview = build && !full ? new TerrainCell(_panel.SelectedMaterial, surface.NextHeight) : surface;
			if (!ProjectFace(cell, preview.SurfaceHeight, top))
				continue;

			var color = full || _panel.Brush == TerrainBrush.Erase ? new Color("ff785e")
				: build ? new Color("7bffbd") : new Color("7feaff");
			if (build && !full && ProjectFace(cell, preview.Height - 1, bottom))
			{
				overlay.DrawPolyline(bottom, new Color(color, 0.75f), 1.5f, true);
				for (var i = 0; i < 4; i++)
				{
					overlay.DrawLine(top[i], bottom[i], color, 1.5f, true);
					FillFace(overlay, [bottom[i], bottom[i + 1], top[i + 1], top[i]], new Color(color, 0.11f));
				}
			}

			FillFace(overlay, top.AsSpan(0, 4), new Color(color, build ? 0.35f : 0.2f));
			overlay.DrawPolyline(top, color, cell == center ? 2.5f : 1f, true);
		}
	}

	private bool ProjectFace(Vector2I cell, float height, Vector2[] outline, int size = 1)
	{
		var corner = new Vector3(cell.X - 0.5f, height, cell.Y - 0.5f);
		for (var i = 0; i < 4; i++)
		{
			var point = _island.ToGlobal(corner + Corners[i] * size);
			if (_camera.IsPositionBehind(point))
				return false;
			outline[i] = _camera.UnprojectPosition(point);
		}
		outline[4] = outline[0];
		return true;
	}

	private static void FillFace(Control overlay, ReadOnlySpan<Vector2> points, Color color)
	{
		if (Mathf.Abs((points[1] - points[0]).Cross(points[3] - points[0])) > 1)
			overlay.DrawColoredPolygon(points, color, ReadOnlySpan<Vector2>.Empty, null);
	}
}
#endif
