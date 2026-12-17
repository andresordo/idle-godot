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
		{ Items.BronzeAxe.Id, "res://Assets/Sprites/Items/BronzeAxe.png" },
		{ Items.RawShrimp.Id, "res://Assets/Sprites/Items/RawShrimp.png" },
		{ Items.RawSardine.Id, "res://Assets/Sprites/Items/RawSardine.png" },
		{ Items.RawTrout.Id, "res://Assets/Sprites/Items/RawTrout.png" },
		{ Items.FishermanHat.Id, "res://Assets/Sprites/Items/FishermanHat.png" },
		{ Items.FishermanShirt.Id, "res://Assets/Sprites/Items/FishermanShirt.png" },
		{ Items.FishermanTrousers.Id, "res://Assets/Sprites/Items/FishermanTrousers.png" }
	};

	public static Texture2D Get(ItemId itemId)
	{
		if (Paths.TryGetValue(itemId, out var path))
			return GD.Load<Texture2D>(path);

		GD.PushError($"No inventory icon registered for item {itemId.Value}.");
		return null;
	}
}
