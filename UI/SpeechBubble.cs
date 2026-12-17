using System;
using System.Collections.Generic;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;
using Idle.Simulation.State;

namespace Idle.UI;

[Tool]
public partial class SpeechBubble : Control
{
	private const int TailHeight = 5;
	private const int TailInset = 9;
	private const int ScreenMargin = 6;

	private Label _body;
	private PanelContainer _menu;
	private Polygon2D _tail;
	private VBoxContainer _options;
	private VBoxContainer _trade;
	private VBoxContainer _offers;
	private VBoxContainer _details;
	private Button _buy;
	private Label _cost;
	private readonly List<(TradeOffer Offer, Button Button)> _offerButtons = new();
	private TradeOffer _selection;
	private MerchantId _merchant;
	private PlayerState _player;
	private long _inventoryRevision;

	public event Action MenuDismissed;
	public event Action<ItemId> PurchaseRequested;

	private bool MenuVisible
	{
		get;
		set
		{
			if (field == value)
				return;

			field = value;
			Refresh();
		}
	}

	[Export(PropertyHint.MultilineText)]
	public string Text
	{
		get;
		set
		{
			value ??= string.Empty;
			if (field == value)
				return;

			field = value;
			if (IsNodeReady())
				Refresh();
		}
	} = string.Empty;

	public override void _Ready()
	{
		_body = GetNode<Label>("Body");
		_menu = GetNode<PanelContainer>("Menu");
		_tail = GetNode<Polygon2D>("Tail");
		_options = _menu.GetNode<VBoxContainer>("Options");
		_trade = _menu.GetNode<VBoxContainer>("Trade");
		_offers = _trade.GetNode<VBoxContainer>("Offers");
		_details = _menu.GetNode<VBoxContainer>("Details");
		_buy = _details.GetNode<Button>("Actions/Buy");
		_cost = _details.GetNode<Label>("Price/Cost");
		_options.GetNode<Button>("Trade").Pressed += ShowTrade;
		_trade.GetNode<Button>("Back").Pressed += ShowOptions;
		_details.GetNode<Button>("Actions/Back").Pressed += ShowTrade;
		_buy.Pressed += () => PurchaseRequested?.Invoke(_selection.ItemId);
		_body.Resized += PositionBubble;
		_menu.MinimumSizeChanged += _menu.ResetSize;
		_menu.Resized += PositionBubble;
		GetViewport().SizeChanged += PositionBubble;
		SetNotifyTransform(true);
		Refresh();
	}

	public void ShowText(string text)
	{
		MenuVisible = false;
		Text = text;
	}

	public void ShowMenu(MerchantId merchant, PlayerState player)
	{
		if (_merchant != merchant)
			BuildOffers(merchant);

		if (!MenuVisible || _player != player)
		{
			_player = player;
			Text = string.Empty;
			ShowOptions();
			MenuVisible = true;
		}

		if (_selection != null && _inventoryRevision != player.Inventory.Revision)
			RefreshPrice();
	}

	private void BuildOffers(MerchantId merchant)
	{
		_merchant = merchant;
		ShowOptions();
		foreach (var (_, button) in _offerButtons)
		{
			_offers.RemoveChild(button);
			button.QueueFree();
		}
		_offerButtons.Clear();
		foreach (var offer in GameContent.GetOffers(merchant))
		{
			var button = new Button
			{
				Icon = ItemIcons.Get(offer.ItemId),
				Alignment = HorizontalAlignment.Left,
				MouseDefaultCursorShape = CursorShape.PointingHand
			};
			button.Pressed += () => ShowDetails(offer);
			_offerButtons.Add((offer, button));
			_offers.AddChild(button);
		}
	}

	private void ShowOptions()
	{
		_selection = null;
		_trade.Hide();
		_details.Hide();
		_options.Show();
	}

	private void ShowTrade()
	{
		if (_offerButtons.Count == 0)
		{
			DismissMenu();
			return;
		}

		_selection = null;
		foreach (var (offer, button) in _offerButtons)
		{
			button.Disabled = _player.OwnsItem(offer.ItemId);
			button.Text = offer.ShortName + (button.Disabled ? "  (Owned)" : "");
		}
		_options.Hide();
		_details.Hide();
		_trade.Show();
	}

	private void ShowDetails(TradeOffer offer)
	{
		_selection = offer;
		_details.GetNode<TextureRect>("Product/Icon").Texture = ItemIcons.Get(offer.ItemId);
		_details.GetNode<Label>("Product/Name").Text = GameContent.GetItem(offer.ItemId).Name;
		_details.GetNode<TextureRect>("Price/Icon").Texture = ItemIcons.Get(offer.CostItemId);
		RefreshPrice();
		_trade.Hide();
		_details.Show();
	}

	private void RefreshPrice()
	{
		var offer = _selection;
		var owned = _player.OwnsItem(offer.ItemId);
		var quantity = _player.Inventory.GetQuantity(offer.CostItemId);
		_cost.Text = $"{GameContent.GetItem(offer.CostItemId).Name}  {MenuBar.FormatQuantity(quantity)}/{offer.CostQuantity}";
		_buy.Text = owned ? "Owned" : "Buy";
		_buy.Disabled = owned || quantity < offer.CostQuantity;
		_inventoryRevision = _player.Inventory.Revision;
	}

	public override void _Input(InputEvent @event)
	{
		if (!MenuVisible)
			return;

		if (@event.IsActionPressed("ui_cancel"))
		{
			if (_details.Visible)
				ShowTrade();
			else if (_trade.Visible)
				ShowOptions();
			else
				DismissMenu();
			GetViewport().SetInputAsHandled();
		}
		else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click
			&& !new Rect2(Vector2.Zero, _menu.Size).HasPoint(_menu.MakeCanvasPositionLocal(click.Position)))
		{
			DismissMenu();
		}
	}

	private void DismissMenu()
	{
		MenuVisible = false;
		MenuDismissed?.Invoke();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationTransformChanged && IsNodeReady())
			PositionBubble();
	}

	private void Refresh()
	{
		_menu.Visible = MenuVisible;
		_body.Visible = !MenuVisible && !string.IsNullOrWhiteSpace(Text);
		_tail.Visible = _menu.Visible || _body.Visible;
		_body.Text = Text;
		if (_body.Visible)
		{
			_body.AutowrapMode = TextServer.AutowrapMode.Off;
			var width = _body.GetBoundMinimumSize().X;
			_body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			_body.Size = new Vector2(width, 0);
		}
		PositionBubble();
	}

	private void PositionBubble()
	{
		if (!_tail.Visible)
			return;

		Control panel = MenuVisible ? _menu : _body;
		var width = panel.Size.X;
		var speakerX = GlobalPosition.X;
		var maxLeft = Mathf.Max(ScreenMargin, GetViewportRect().Size.X - ScreenMargin - width);
		var left = Mathf.Clamp(speakerX - width / 2, ScreenMargin, maxLeft);
		panel.Position = new Vector2(left - speakerX, -panel.Size.Y - TailHeight).Round();
		var tailX = Mathf.Clamp(0, panel.Position.X + TailInset, panel.Position.X + width - TailInset);
		_tail.Position = new Vector2(tailX, 0);
	}
}
