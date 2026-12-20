using System.Collections.Generic;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

public partial class InventoryView : VBoxContainer
{
	private readonly Dictionary<ItemId, Texture2D> _icons = new()
	{
		[Items.Log.Id] = GD.Load<Texture2D>("res://Assets/Textures/ItemIcons/Log.png"),
		[Items.RawShrimp.Id] = GD.Load<Texture2D>("res://Assets/Textures/ItemIcons/RawShrimp.png"),
		[Items.RawSardine.Id] = GD.Load<Texture2D>("res://Assets/Textures/ItemIcons/RawSardine.png"),
		[Items.RawTrout.Id] = GD.Load<Texture2D>("res://Assets/Textures/ItemIcons/RawTrout.png")
	};
	private readonly List<(TextureRect Icon, Label Name, Label Quantity)> _rows = new();
	private PanelContainer _panel;
	private GridContainer _items;
	private Label _empty;
	private long _displayedRevision = -1;

	public override void _Ready()
	{
		_panel = GetNode<PanelContainer>("Panel");
		_items = _panel.GetNode<GridContainer>("Scroll/Items");
		_empty = _items.GetNode<Label>("Empty");
		GetNode<Button>("Toggle").Toggled += open => _panel.Visible = open;
	}

	public void Refresh(InventoryState inventory)
	{
		if (!_panel.Visible || _displayedRevision == inventory.Revision)
			return;

		var count = 0;
		foreach (var slot in inventory.Slots)
		{
			if (slot is not ItemStack stack)
				continue;

			if (count == _rows.Count)
				AddRow();

			var row = _rows[count++];
			row.Icon.Texture = _icons.GetValueOrDefault(stack.ItemId);
			row.Name.Text = GameContent.GetItem(stack.ItemId).Name;
			row.Quantity.Text = stack.Quantity.ToString("N0");
		}

		_empty.Visible = count == 0;
		for (var i = 0; i < _rows.Count; i++)
		{
			var row = _rows[i];
			row.Icon.Visible = row.Name.Visible = row.Quantity.Visible = i < count;
		}
		_displayedRevision = inventory.Revision;
	}

	private void AddRow()
	{
		var icon = new TextureRect
		{
			CustomMinimumSize = new Vector2(48, 48),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			TextureFilter = TextureFilterEnum.Nearest,
			MouseFilter = MouseFilterEnum.Ignore
		};
		var name = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		var quantity = new Label { HorizontalAlignment = HorizontalAlignment.Right };
		quantity.AddThemeColorOverride("font_color", new Color(1, 0.81f, 0.32f));
		_items.AddChild(icon);
		_items.AddChild(name);
		_items.AddChild(quantity);
		_rows.Add((icon, name, quantity));
	}
}
