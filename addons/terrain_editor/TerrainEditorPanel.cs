#if TOOLS
using System;
using System.Linq;
using Godot;
using Godot.Collections;

public enum TerrainBrush { Paint, Raise, Lower, Erase, Pick, Build, AddChunk }

[Tool]
public partial class TerrainEditorPanel : ScrollContainer
{
	private Dictionary<TerrainMaterial, Button> _materials = [];
	private Dictionary<TerrainBrush, Button> _tools = [];
	private HSlider _size;
	private Label _sizeValue;
	private Label _hint;
	private Label _hover;
	private TerrainMaterial _material = TerrainMaterial.Grass;

	[Signal] public delegate void SettingsChangedEventHandler();

	public TerrainBrush Brush { get; private set; }
	public int Radius => Brush is TerrainBrush.Build or TerrainBrush.Pick ? 0 : (int)_size.Value;
	public TerrainMaterial SelectedMaterial => _material;

	public override void _Ready()
	{
		var scale = EditorInterface.Singleton.GetEditorScale();
		_size = new() { MaxValue = 4, Step = 1, TickCount = 5 };
		_sizeValue = new();
		_hint = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
		_hover = new();
		HorizontalScrollMode = ScrollMode.Disabled;
		SizeFlagsVertical = SizeFlags.ExpandFill;
		var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		foreach (var side in new[] { "left", "top", "right", "bottom" })
			margin.AddThemeConstantOverride("margin_" + side, Mathf.RoundToInt(8 * scale));
		AddChild(margin);

		var content = new VBoxContainer { CustomMinimumSize = new Vector2(192 * scale, 0) };
		content.AddThemeConstantOverride("separation", Mathf.RoundToInt(7 * scale));
		margin.AddChild(content);
		content.AddChild(Heading("Terrain"));
		var tools = new ButtonGroup();
		var surface = new HBoxContainer();
		var elevation = new HBoxContainer();
		content.AddChild(surface);
		content.AddChild(elevation);
		AddTool(surface, tools, TerrainBrush.Paint, "Edit");
		AddTool(surface, tools, TerrainBrush.Build, "Add");
		AddTool(surface, tools, TerrainBrush.Pick, "ColorPick");
		AddTool(elevation, tools, TerrainBrush.Raise, "ArrowUp");
		AddTool(elevation, tools, TerrainBrush.Lower, "ArrowDown");
		AddTool(elevation, tools, TerrainBrush.Erase, "Eraser");
		AddTool(content, tools, TerrainBrush.AddChunk, "Add");
		content.AddChild(_hint);
		_hint.CustomMinimumSize = new Vector2(0, _hint.GetLineHeight() * 2);
		content.AddChild(new HSeparator());

		var sizeRow = new HBoxContainer();
		content.AddChild(sizeRow);
		sizeRow.AddChild(new Label { Text = "Size" });
		_size.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_size.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		_size.Scrollable = false;
		_size.TooltipText = "Width and depth of the square brush";
		_size.ValueChanged += _ => UpdateSettings();
		sizeRow.AddChild(_size);
		sizeRow.AddChild(_sizeValue);
		content.AddChild(new HSeparator());
		content.AddChild(Heading("Material"));
		var palette = new GridContainer { Columns = 2 };
		content.AddChild(palette);
		var materials = new ButtonGroup();
		foreach (var material in Enum.GetValues<TerrainMaterial>())
		{
			if (material == TerrainMaterial.Empty)
				continue;
			var button = new Button
			{
				Text = MaterialName(material),
				Alignment = HorizontalAlignment.Left,
				ButtonGroup = materials,
				ToggleMode = true,
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				TooltipText = $"Select {MaterialName(material)}"
			};
			foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
				button.AddThemeColorOverride($"icon_{state}_color", Colors.White);
			button.Pressed += SelectPressedMaterial;
			palette.AddChild(button);
			_materials.Add(material, button);
		}
		StyleSelection(scale);
		VisibilityChanged += LoadSwatches;
		content.AddChild(new HSeparator());
		content.AddChild(Heading("Under cursor"));
		content.AddChild(_hover);
		SetHover(null);
		SelectMaterial(_material);
	}

	private void StyleSelection(float scale)
	{
		var accent = GetThemeColor("accent_color", "Editor");
		var text = accent.Lerp(GetThemeColor("font_color", "Button"), 0.45f);
		var style = GetThemeStylebox("pressed", "Button").Duplicate() as StyleBoxFlat;
		if (style != null)
		{
			style.BorderColor = accent;
			style.SetBorderWidthAll(Mathf.RoundToInt(2 * scale));
		}

		void Apply(Button button)
		{
			button.AddThemeColorOverride("font_pressed_color", text);
			button.AddThemeColorOverride("font_hover_pressed_color", text);
			if (style == null)
				return;
			button.AddThemeStyleboxOverride("pressed", style);
			button.AddThemeStyleboxOverride("hover_pressed", style);
		}

		foreach (var button in _tools.Values)
			Apply(button);
		foreach (var button in _materials.Values)
			Apply(button);
	}

	private void LoadSwatches()
	{
		const string path = "res://Assets/Textures/Terrain.png";
		if (!IsVisibleInTree() || !ResourceLoader.Exists(path) || GD.Load(path) is not TextureLayered tiles)
			return;

		var size = Mathf.RoundToInt(24 * EditorInterface.Singleton.GetEditorScale());
		foreach (var (material, button) in _materials)
		{
			var layer = TerrainGeometry.GetTopTextureLayer(material);
			if (layer >= tiles.GetLayers())
				continue;
			using var tile = tiles.GetLayerData(layer);
			if (tile == null || tile.IsEmpty())
				continue;
			tile.Resize(size, size, Image.Interpolation.Nearest);
			button.Icon = ImageTexture.CreateFromImage(tile);
		}
		VisibilityChanged -= LoadSwatches;
	}

	private void SelectPressedMaterial()
	{
		var material = _materials.First(pair => pair.Value.ButtonPressed).Key;
		SelectMaterial(material);
	}

	private void SelectPressedTool() => SelectTool(_tools.First(pair => pair.Value.ButtonPressed).Key);

	public void SelectMaterial(TerrainMaterial material)
	{
		if (material == TerrainMaterial.Empty)
			return;
		_material = material;
		_materials[material].ButtonPressed = true;
		SelectTool(Brush == TerrainBrush.Build ? TerrainBrush.Build : TerrainBrush.Paint);
	}

	public void SetHover(Vector2I? position, TerrainMap map = null)
	{
		if (position is not { } point)
		{
			_hover.Text = "X  —      Z  —\nHover over the map";
			return;
		}

		var chunk = map.ChunkAt(point);
		var cell = map.GetCell(point);
		var surface = cell.Material == TerrainMaterial.Empty
			? "Empty"
			: $"{MaterialName(cell.Material)}  ·  Height {cell.Height}";
		if (Brush == TerrainBrush.Build)
			surface += cell.Height == TerrainMap.MaxHeight ? "\nMaximum height" : $"\nBuild {MaterialName(SelectedMaterial)} at {cell.NextHeight}";
		else if (Brush == TerrainBrush.AddChunk)
			surface = map.Contains(point) ? "Already exists" : $"Add {TerrainChunk.Size} × {TerrainChunk.Size} water";
		_hover.Text = $"Chunk  {chunk.X}, {chunk.Y}\nX  {point.X}      Z  {point.Y}\n{surface}";
	}

	private Label Heading(string text)
	{
		var label = new Label { Text = text };
		label.AddThemeFontOverride("font", GetThemeFont("bold", "EditorFonts"));
		return label;
	}

	private void AddTool(BoxContainer row, ButtonGroup group, TerrainBrush brush, string icon)
	{
		var button = new Button
		{
			Text = brush == TerrainBrush.AddChunk ? "Add Chunk" : brush.ToString(),
			Icon = HasThemeIcon(icon, "EditorIcons") ? GetThemeIcon(icon, "EditorIcons") : null,
			ToggleMode = true,
			ButtonGroup = group,
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		button.Pressed += SelectPressedTool;
		row.AddChild(button);
		_tools.Add(brush, button);
	}

	private void SelectTool(TerrainBrush brush)
	{
		Brush = brush;
		_tools[brush].ButtonPressed = true;
		_size.Editable = brush is not (TerrainBrush.Pick or TerrainBrush.Build or TerrainBrush.AddChunk);
		_hint.Text = brush switch
		{
			TerrainBrush.Paint => "Replace the top material. Height stays the same.",
			TerrainBrush.Build => "Click to place one block in the highlighted space.",
			TerrainBrush.Erase => "Remove the top block and reveal the layer below.",
			TerrainBrush.Pick => "Click a block to sample its material.",
			TerrainBrush.AddChunk => "Click outside the map to add a chunk of water.",
			TerrainBrush.Raise => "Click or drag to raise blocks by one level.",
			TerrainBrush.Lower => "Click or drag to lower blocks by one level.",
			_ => throw new ArgumentOutOfRangeException(nameof(brush))
		};
		UpdateSettings();
	}

	private void UpdateSettings()
	{
		var width = Brush == TerrainBrush.AddChunk ? TerrainChunk.Size : Radius * 2 + 1;
		_sizeValue.Text = $"{width} × {width}";
		EmitSignal(SignalName.SettingsChanged);
	}

	private static string MaterialName(TerrainMaterial material) => material switch
	{
		TerrainMaterial.OakPlanks => "Planks",
		TerrainMaterial.OakLog => "Log",
		_ => material.ToString()
	};
}
#endif
