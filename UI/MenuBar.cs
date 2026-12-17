using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

namespace Idle.UI;

public partial class MenuBar : TextureRect
{
	private readonly List<InventorySlot> _slots = new();
	private readonly Dictionary<EquipmentSlot, InventorySlot> _equipmentSlots = new();
	private readonly Dictionary<SkillId, Label> _skillLevels = new();
	private ProgressBar _healthBar;
	private HBoxContainer _activity;
	private Label _activityName;
	private Label _totalExperience;
	private Activity _displayedActivity;
	private (PlayerState Player, long Experience) _displayedExperience;
	private GridContainer _inventoryGrid;
	private InventorySlot _selectedSlot;
	private Label _itemName;
	private ItemId? _tooltipItem;
	private (InventoryState Inventory, long Revision) _displayedInventory;

	public event Action<ItemId, int, int> InventoryMoveRequested;
	public event Action<ItemId, EquipmentSlot> EquipRequested;
	public event Action<EquipmentSlot, int, int> UnequipRequested;

	public override void _Ready()
	{
		_healthBar = GetNode<ProgressBar>("%HealthBar");
		_activity = GetNode<HBoxContainer>("%Activity");
		_activityName = GetNode<Label>("%ActivityName");
		_totalExperience = GetNode<Label>("%TotalExperience");
		BuildSkillGrid(GetNode<GridContainer>("%SkillSlots"));
		BuildEquipmentSlots(GetNode<VBoxContainer>("%EquipmentSlots"));
		_inventoryGrid = GetNode<GridContainer>("%InventorySlots");
		_itemName = GetNode<Label>("%ItemName");
		var inventoryPanel = GetNode<PanelContainer>("%InventoryPanel");
		inventoryPanel.MinimumSizeChanged += inventoryPanel.ResetSize;
		inventoryPanel.Hidden += ClearSelection;
		BindPanel(GetNode<TextureButton>("%Settings"), GetNode<MenuBackdrop>("%SettingsPanel"));
		BindPanel(GetNode<TextureButton>("%Skills"), GetNode<PanelContainer>("%SkillsPanel"));
		BindPanel(GetNode<TextureButton>("%Toolbelt"), GetNode<MenuBackdrop>("%ToolbeltPanel"));
		BindPanel(GetNode<TextureButton>("%Inventory"), inventoryPanel);
	}

	public void Refresh(PlayerState player)
	{
		var healthRatio = (double)player.CurrentHealth / player.MaxHealth;
		if (healthRatio is > 0 and < 1)
		{
			var onePixel = 1.0 / _healthBar.Size.X;
			healthRatio = Math.Clamp(healthRatio, onePixel, 1 - onePixel);
		}

		_healthBar.Ratio = healthRatio;
		RefreshStatus(player);
		RefreshInventory(player);
		RefreshItemName();
	}

	private void RefreshStatus(PlayerState player)
	{
		if (_displayedActivity != player.Activity)
		{
			_displayedActivity = player.Activity;
			_activityName.Text = player.Activity switch
			{
				Activity.Skilling skilling => GameContent.GetSkill(GameContent.GetSkillAction(skilling.ActionId).SkillId).Name,
				Activity.Combat => "Combat",
				_ => string.Empty
			};
			_activity.Visible = _activityName.Text.Length > 0;
		}

		if (_displayedExperience != (player, player.TotalExperience))
		{
			_displayedExperience = (player, player.TotalExperience);
			_totalExperience.Text = player.TotalExperience.ToString("N0");
			foreach (var (skillId, label) in _skillLevels)
				label.Text = player.GetSkillLevel(skillId).ToString();
		}
	}

	private void BuildSkillGrid(GridContainer grid)
	{
		const int rows = 3;
		(SkillId Id, string Icon)[] skills =
		[
			(Skills.Woodcutting.Id, "res://Assets/Sprites/Skills/Woodcutting.png"),
			(Skills.Fishing.Id, "res://Assets/Sprites/Skills/Fishing.png"),
			(Skills.Melee.Id, "res://Assets/Sprites/Skills/Melee.png")
		];

		var size = Vector2.One * MenuBackdrop.PixelsPerBlock;
		for (var index = 0; index < rows * grid.Columns; index++)
		{
			var slot = new Panel { CustomMinimumSize = size, MouseFilter = MouseFilterEnum.Ignore };
			slot.AddThemeStyleboxOverride("panel", CreateSlotBackground(index, grid.Columns));
			grid.AddChild(slot);
			if (index >= skills.Length)
				continue;

			var (skillId, icon) = skills[index];
			slot.AddChild(new TextureRect
			{
				Texture = GD.Load<Texture2D>(icon),
				MouseFilter = MouseFilterEnum.Ignore
			});
			var level = new Label
			{
				Size = size,
				ThemeTypeVariation = "SmallLabel",
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom,
				MouseFilter = MouseFilterEnum.Ignore
			};
			level.AddThemeColorOverride("font_outline_color", new Color("151721"));
			level.AddThemeConstantOverride("outline_size", 2);
			slot.AddChild(level);
			_skillLevels.Add(skillId, level);
		}
	}

	private static StyleBoxFlat CreateSlotBackground(int index, int columns) => new()
	{
		BgColor = new Color("1b1f29f2"),
		BorderColor = new Color("46546d"),
		BorderWidthLeft = index % columns > 0 ? 1 : 0,
		BorderWidthTop = index >= columns ? 1 : 0
	};

	private void RefreshItemName()
	{
		var viewport = GetViewport();
		if (viewport.GuiGetHoveredControl() is not InventorySlot { Item: ItemId itemId } slot
			|| viewport.GuiIsDragging())
		{
			_itemName.Hide();
			_tooltipItem = null;
			return;
		}

		if (_tooltipItem != itemId)
		{
			_tooltipItem = itemId;
			_itemName.Text = GameContent.GetItem(itemId).Name;
			_itemName.ResetSize();
			_itemName.Show();
		}

		var center = slot.GetGlobalRect().GetCenter() + Vector2.Down * MenuBackdrop.PixelsPerBlock;
		var position = (center - _itemName.Size / 2).Round();
		_itemName.GlobalPosition = position.Min(GetViewportRect().End - _itemName.Size);
	}

	private void BuildEquipmentSlots(VBoxContainer container)
	{
		foreach (var equipment in Enum.GetValues<EquipmentSlot>())
		{
			var silhouette = GD.Load<Texture2D>($"res://Assets/Sprites/UI/Empty{equipment}.png");
			var slot = new InventorySlot(this, _equipmentSlots.Count, 1, equipment, silhouette);
			container.AddChild(slot);
			_equipmentSlots.Add(equipment, slot);
		}
	}

	private void RefreshInventory(PlayerState player)
	{
		var inventory = player.Inventory;
		if (_displayedInventory == (inventory, inventory.Revision))
			return;

		var slots = inventory.Slots;
		if (_displayedInventory.Inventory != inventory)
			ClearSelection();

		foreach (var (equipment, slot) in _equipmentSlots)
			slot.Display(player.GetEquippedItem(equipment));

		ResizeInventoryGrid(slots);
		for (var index = 0; index < _slots.Count; index++)
		{
			var stack = index < slots.Count ? slots[index] : null;
			_slots[index].Display(stack?.ItemId, stack?.Quantity ?? 0);
		}

		_displayedInventory = (inventory, inventory.Revision);
	}

	private void PressSlot(InventorySlot slot)
	{
		if (_selectedSlot != null)
			RequestMove(slot);
		else if (slot.Item.HasValue)
			SelectSlot(slot);
	}

	private void SelectSlot(InventorySlot slot)
	{
		ClearSelection();
		_selectedSlot = slot;
		slot.SetSelected(true);
		if (slot.Equipment == null && slot.Item is ItemId id && GameContent.GetItem(id).EquipmentSlot is { } equipment)
			_equipmentSlots[equipment].SetCompatible();
	}

	private bool CanMoveTo(InventorySlot destination)
	{
		if (_selectedSlot is not { Item: ItemId id } source || source == destination)
			return false;

		if (destination.Equipment is { } target)
			return source.Equipment == null && GameContent.GetItem(id).EquipmentSlot == target;

		return source.Equipment == null || destination.Item is not ItemId other
			|| GameContent.GetItem(other).EquipmentSlot == source.Equipment;
	}

	private void RequestMove(InventorySlot destination)
	{
		var source = _selectedSlot;
		var valid = CanMoveTo(destination);
		ClearSelection();
		if (!valid || source.Item is not ItemId itemId)
			return;

		if (destination.Equipment is { } target)
			EquipRequested?.Invoke(itemId, target);
		else if (source.Equipment is { } equipment)
			UnequipRequested?.Invoke(equipment, destination.Index, _slots.Count);
		else
			InventoryMoveRequested?.Invoke(itemId, destination.Index, _slots.Count);
	}

	private void ClearSelection()
	{
		if (_selectedSlot == null)
			return;

		_selectedSlot.SetSelected(false);
		foreach (var slot in _equipmentSlots.Values)
			slot.SetSelected(false);
		_selectedSlot = null;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationDragEnd)
			ClearSelection();
	}

	private void ResizeInventoryGrid(IReadOnlyList<ItemStack?> slots)
	{
		var columns = _inventoryGrid.Columns;
		var rows = Math.Max(_equipmentSlots.Count, (slots.Count + columns - 1) / columns);
		if (slots.Count == rows * columns && !slots.Contains(null))
			rows++;
		var slotCount = rows * columns;
		while (_slots.Count < slotCount)
		{
			var slot = new InventorySlot(this, _slots.Count, columns);
			_inventoryGrid.AddChild(slot);
			_slots.Add(slot);
		}
		while (_slots.Count > slotCount)
		{
			var slot = _slots[^1];
			if (slot == _selectedSlot)
				ClearSelection();
			_inventoryGrid.RemoveChild(slot);
			slot.QueueFree();
			_slots.RemoveAt(_slots.Count - 1);
		}
	}

	internal static string FormatQuantity(long quantity)
	{
		const string suffixes = "KMBTqQ";
		if (quantity < 10_000)
			return quantity.ToString();

		var magnitude = 0;
		while (quantity >= 1000)
		{
			quantity /= 1000;
			magnitude++;
		}

		return $"{quantity}{suffixes[magnitude - 1]}";
	}

	private static void BindPanel(TextureButton button, Control panel)
	{
		const float slidePixels = 3f;
		const double openSeconds = 0.09;
		var restingY = panel.Position.Y;
		var color = panel.Modulate;
		Tween opening = null;

		void SetOpenProgress(float progress)
		{
			var offset = Mathf.Round(slidePixels * (1f - progress));
			panel.Position = panel.Position with { Y = restingY - offset };
			panel.Modulate = color with { A = color.A * progress };
		}

		button.ActionMode = BaseButton.ActionModeEnum.Press;
		panel.Visible = button.ButtonPressed;
		button.Toggled += pressed =>
		{
			panel.Visible = pressed;
			if (!pressed)
			{
				opening?.Kill();
				opening = null;
				SetOpenProgress(1f);
				return;
			}

			SetOpenProgress(0f);
			opening = panel.CreateTween();
			opening.TweenMethod(Callable.From<float>(SetOpenProgress), 0f, 1f, openSeconds)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
		};
	}

	private sealed partial class InventorySlot : Button
	{
		private readonly MenuBar _menu;
		private readonly StyleBoxFlat _background;
		private readonly Texture2D _silhouette;
		private readonly TextureRect _icon = new()
		{
			MouseFilter = MouseFilterEnum.Ignore,
			StretchMode = TextureRect.StretchModeEnum.KeepCentered
		};
		private readonly Label _count = new()
		{
			Size = Vector2.One * MenuBackdrop.PixelsPerBlock,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			MouseFilter = MouseFilterEnum.Ignore
		};
		private long _quantity;
		private bool _touchPress;
		private bool _dragged;

		public int Index { get; }
		public EquipmentSlot? Equipment { get; }
		public ItemId? Item { get; private set; }

		public InventorySlot(MenuBar menu, int index, int columns, EquipmentSlot? equipment = null, Texture2D silhouette = null)
		{
			_menu = menu;
			Index = index;
			Equipment = equipment;
			_silhouette = silhouette;
			_icon.Texture = silhouette;
			CustomMinimumSize = Vector2.One * MenuBackdrop.PixelsPerBlock;
			FocusMode = FocusModeEnum.None;
			MouseFilter = MouseFilterEnum.Pass;
			Pressed += () =>
			{
				if (!_dragged)
					_menu.PressSlot(this);
			};
			_background = CreateSlotBackground(index, columns);
			AddThemeStyleboxOverride("normal", _background);
			AddThemeStyleboxOverride("hover", _background);
			AddThemeStyleboxOverride("pressed", _background);
			AddThemeStyleboxOverride("hover_pressed", _background);
			_count.AddThemeFontSizeOverride("font_size", 9);
			_count.AddThemeColorOverride("font_color", Colors.White);
			_count.AddThemeColorOverride("font_outline_color", new Color("151721"));
			_count.AddThemeConstantOverride("outline_size", 3);
			AddChild(_icon);
			_icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			AddChild(_count);
		}

		public override void _GuiInput(InputEvent @event)
		{
			if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press)
			{
				_touchPress = press.Device == InputEvent.DeviceIdEmulation;
				_dragged = false;
			}
		}

		public override Variant _GetDragData(Vector2 atPosition)
		{
			if (_touchPress || !Item.HasValue)
				return default;

			_dragged = true;
			_menu.SelectSlot(this);
			var preview = new Control();
			preview.AddChild(new TextureRect { Texture = _icon.Texture, Position = -CustomMinimumSize / 2 });
			SetDragPreview(preview);
			return this;
		}

		public override bool _CanDropData(Vector2 atPosition, Variant data) =>
			data.AsGodotObject() == _menu._selectedSlot && _menu.CanMoveTo(this);

		public override void _DropData(Vector2 atPosition, Variant data)
		{
			if (data.AsGodotObject() == _menu._selectedSlot)
				_menu.RequestMove(this);
		}

		public void SetSelected(bool selected) =>
			_background.BgColor = selected ? new Color("46546d") : new Color("1b1f29f2");

		public void SetCompatible() => _background.BgColor = new Color("386557");

		public void Display(ItemId? itemId, long quantity = 0)
		{
			if (Item != itemId)
			{
				if (_menu._selectedSlot == this)
					_menu.ClearSelection();
				_icon.Texture = itemId is ItemId id ? ItemIcons.Get(id) : _silhouette;
			}
			if (_quantity != quantity)
				_count.Text = quantity > 0 ? FormatQuantity(quantity) : string.Empty;

			Item = itemId;
			_quantity = quantity;
		}
	}
}
