using System.Collections.Generic;
using Godot;
using Idle.Simulation;
using Idle.Simulation.Content;

namespace Idle.UI;

internal static class ItemIcons
{
	private static readonly Dictionary<ItemId, string> Paths = new()
	{
		{ Items.Log.Id, "res://Assets/Sprites/Items/LogCube.png" },
		{ Items.BronzeAxe.Id, "res://Assets/Sprites/Items/BronzeAxe.png" }
	};

	public static Texture2D Get(ItemId itemId)
	{
		if (Paths.TryGetValue(itemId, out var path))
			return GD.Load<Texture2D>(path);

		GD.PushError($"No inventory icon registered for item {itemId.Value}.");
		return null;
	}
}
