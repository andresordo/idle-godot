using System;
using System.Linq;
using Godot;
using TerrainStacks = Godot.Collections.Dictionary<Godot.Vector2I, string>;

[Tool, GlobalClass]
public partial class TerrainChunk : Resource
{
	public const int Size = 64;
	internal const string MaterialCodes = ".gdrswpbl";
	private char[][] _rows = [];

	[Export] private byte[] TextureOrientations { get; set; } = [];
	[Export] private TerrainStacks Underlayers { get; set; } = [];

	[Export] private string Layout
	{
		get => string.Join('\n', _rows.Select(row => new string(row)));
		set
		{
			_rows = value.Split('\n').Select(row => row.ToCharArray()).ToArray();
			IsValid = ValidateRows();
		}
	}

	public bool IsValid { get; private set; }

	public override void _ValidateProperty(Godot.Collections.Dictionary property)
	{
		var name = property["name"].AsStringName();
		if (name == PropertyName.TextureOrientations || name == PropertyName.Layout || name == PropertyName.Underlayers)
			property["usage"] = (int)PropertyUsageFlags.Storage;
	}

	public TerrainCell GetCell(Vector2I local)
	{
		var row = _rows[local.Y];
		var index = local.X * 2;
		return row[index] == '.' ? default
			: new TerrainCell((TerrainMaterial)MaterialCodes.IndexOf(row[index]), row[index + 1] - '0');
	}

	public TerrainMaterial GetLayer(Vector2I local, TerrainCell surface, int height)
	{
		if (!Underlayers.TryGetValue(local, out var layers) || height >= layers.Length)
			return surface.Material;

		var material = MaterialCodes.IndexOf(layers[height]);
		return material > 0 ? (TerrainMaterial)material : surface.Material;
	}

	public int GetTextureOrientation(Vector2I local)
	{
		var index = local.Y * Size + local.X;
		return (uint)index < TextureOrientations.Length ? TextureOrientations[index] : 0;
	}

#if TOOLS
	public static TerrainChunk CreateWater()
	{
		var row = string.Concat(Enumerable.Repeat("w0", Size));
		var chunk = new TerrainChunk
		{
			Layout = string.Join('\n', Enumerable.Repeat(row, Size)),
			TextureOrientations = new byte[Size * Size]
		};
		for (var i = 0; i < chunk.TextureOrientations.Length; i++)
			chunk.TextureOrientations[i] = (byte)Random.Shared.Next(8);
		return chunk;
	}

	internal void SetStack(Vector2I local, string stack)
	{
		var row = _rows[local.Y];
		var offset = local.X * 2;
		row[offset] = stack.Length == 0 ? '.' : stack[^1];
		row[offset + 1] = stack.Length == 0 ? '.' : (char)('0' + stack.Length - 1);
		if (stack.Length > 1 && stack.AsSpan().ContainsAnyExcept(stack[^1]))
			Underlayers[local] = stack[..^1];
		else
			Underlayers.Remove(local);
	}
#endif

	private bool ValidateRows()
	{
		if (_rows.Length != Size || _rows.Any(row => row.Length != Size * 2))
		{
			GD.PushError($"Terrain chunks must contain {Size} rows of {Size} two-character cells.");
			return false;
		}

		for (var z = 0; z < Size; z++)
		{
			var row = _rows[z];
			for (var i = 0; i < row.Length; i += 2)
			{
				if (row[i] == '.' ? row[i + 1] == '.' : MaterialCodes.Contains(row[i]) && char.IsAsciiDigit(row[i + 1]))
					continue;

				GD.PushError($"Invalid terrain at row {z + 1}, column {i / 2 + 1}. Expected '..' or a material code and height.");
				return false;
			}
		}
		return true;
	}
}
