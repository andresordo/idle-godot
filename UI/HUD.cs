using System;
using Godot;
using Idle.Simulation;
using Idle.Simulation.State;

namespace Idle.UI;

public partial class HUD : CanvasLayer
{
	private SpeechBubble _speechBubble;
	private MenuBar _menuBar;

	public event Action<ItemId, int, int> InventoryMoveRequested;
	public event Action<ItemId, EquipmentSlot> EquipRequested;
	public event Action<EquipmentSlot, int, int> UnequipRequested;
	public event Action<ItemId> PurchaseRequested;
	public event Action NpcMenuDismissed;

	public override void _Ready()
	{
		_speechBubble = GetNode<SpeechBubble>("SpeechBubble");
		_speechBubble.MenuDismissed += () => NpcMenuDismissed?.Invoke();
		_speechBubble.PurchaseRequested += itemId => PurchaseRequested?.Invoke(itemId);
		_menuBar = GetNode<MenuBar>("MenuBar");
		_menuBar.InventoryMoveRequested += (itemId, index, count) => InventoryMoveRequested?.Invoke(itemId, index, count);
		_menuBar.EquipRequested += (itemId, slot) => EquipRequested?.Invoke(itemId, slot);
		_menuBar.UnequipRequested += (slot, index, count) => UnequipRequested?.Invoke(slot, index, count);
	}

	public void ShowInteraction(Vector2 viewportPosition, string text, MerchantId merchant, PlayerState player)
	{
		_speechBubble.Position = (GetFinalTransform().AffineInverse() * viewportPosition).Round();
		if (text == null)
			_speechBubble.ShowMenu(merchant, player);
		else
			_speechBubble.ShowText(text);
	}

	public void HideInteraction() => _speechBubble.ShowText(string.Empty);

	public void Refresh(PlayerState player) => _menuBar.Refresh(player);
}
