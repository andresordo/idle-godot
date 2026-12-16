using System;
using System.Collections.Generic;
using Godot;
using Idle.Simulation;
using Idle.Simulation.State;

namespace Idle.UI;

public partial class MenuBar : TextureRect
{
	private readonly List<InventorySlot> _slots = new();
	private ProgressBar _healthBar;
	private GridContainer _inventoryGrid;
	private (InventoryState Inventory, long Revision) _displayedInventory;

	public override void _Ready()
	{
		_healthBar = GetNode<ProgressBar>("%HealthBar");
		_inventoryGrid = GetNode<GridContainer>("%InventorySlots");
		var inventoryPanel = GetNode<PanelContainer>("%InventoryPanel");
		inventoryPanel.MinimumSizeChanged += inventoryPanel.ResetSize;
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
		RefreshInventory(player.Inventory);
	}

	private void RefreshInventory(InventoryState inventory)
	{
		if (_displayedInventory == (inventory, inventory.Revision))
			return;

		ResizeInventoryGrid(inventory.Stacks.Count);
		var index = 0;
		foreach (var (itemId, quantity) in inventory.Stacks)
			_slots[index++].Display(itemId, quantity);
		while (index < _slots.Count)
			_slots[index++].Display(null, 0);

		_displayedInventory = (inventory, inventory.Revision);
	}

	private void ResizeInventoryGrid(int stackCount)
	{
		const int minimumRows = 2;
		var columns = _inventoryGrid.Columns;
		var rows = Math.Max(minimumRows, (stackCount + columns - 1) / columns);
		var slotCount = rows * columns;
		while (_slots.Count < slotCount)
		{
			var slot = new InventorySlot(_slots.Count / columns, _slots.Count % columns);
			_inventoryGrid.AddChild(slot.Panel);
			_slots.Add(slot);
		}
		while (_slots.Count > slotCount)
		{
			var panel = _slots[^1].Panel;
			_inventoryGrid.RemoveChild(panel);
			panel.QueueFree();
			_slots.RemoveAt(_slots.Count - 1);
		}
	}

	private static string FormatQuantity(long quantity)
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

	private sealed class InventorySlot
	{
		private readonly TextureRect _icon = new() { MouseFilter = MouseFilterEnum.Ignore };
		private readonly Label _count = new()
		{
			Size = Vector2.One * MenuBackdrop.PixelsPerBlock,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			MouseFilter = MouseFilterEnum.Ignore
		};
		private ItemId? _itemId;
		private long _quantity;

		public Panel Panel { get; } = new()
		{
			CustomMinimumSize = Vector2.One * MenuBackdrop.PixelsPerBlock,
			MouseFilter = MouseFilterEnum.Ignore
		};

		public InventorySlot(int row, int column)
		{
			Panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
			{
				BgColor = new Color("1b1f29f2"),
				BorderColor = new Color("46546d"),
				BorderWidthLeft = column > 0 ? 1 : 0,
				BorderWidthTop = row > 0 ? 1 : 0
			});
			_count.AddThemeFontSizeOverride("font_size", 9);
			_count.AddThemeColorOverride("font_color", Colors.White);
			_count.AddThemeColorOverride("font_outline_color", new Color("151721"));
			_count.AddThemeConstantOverride("outline_size", 3);
			Panel.AddChild(_icon);
			Panel.AddChild(_count);
		}

		public void Display(ItemId? itemId, long quantity)
		{
			if (_itemId != itemId)
				_icon.Texture = itemId is ItemId id ? ItemIcons.Get(id) : null;
			if (_quantity != quantity)
				_count.Text = quantity > 0 ? FormatQuantity(quantity) : string.Empty;

			_itemId = itemId;
			_quantity = quantity;
		}
	}
}
