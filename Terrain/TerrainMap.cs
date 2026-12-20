using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TerrainStacks = Godot.Collections.Dictionary<Godot.Vector2I, string>;

public enum TerrainMaterial { Empty, Grass, Dirt, Stone, Sand, Water, Path, OakPlanks, OakLog }

public readonly record struct TerrainCell(TerrainMaterial Material, int Height)
{
	public int NextHeight => Material == TerrainMaterial.Empty ? 0 : Height + 1;
	public float SurfaceHeight => Material == TerrainMaterial.Water ? Height - 0.25f : Height;
}

[Tool, GlobalClass]
public partial class TerrainMap : Resource
{
	public const int MaxHeight = 9;

	private Dictionary<Vector2I, TerrainChunk> _chunks = [];

	[Export] public Vector2I Origin
	{
		get;
		set
		{
			field = value;
			EmitChanged();
		}
	}

	[Export] private Godot.Collections.Dictionary<Vector2I, TerrainChunk> Chunks
	{
		get => new(_chunks);
		set
		{
			_chunks = new(value);
			EmitChanged();
		}
	}

	public bool IsValid => _chunks.Count > 0 && _chunks.Values.All(chunk => chunk is { IsValid: true });

	public override void _ValidateProperty(Godot.Collections.Dictionary property)
	{
		if (property["name"].AsStringName() == PropertyName.Chunks)
			property["usage"] = (int)PropertyUsageFlags.Storage;
	}

	public Vector2I ChunkAt(Vector2I cell)
	{
		var offset = cell - Origin;
		return new Vector2I(Mathf.FloorToInt((double)offset.X / TerrainChunk.Size),
			Mathf.FloorToInt((double)offset.Y / TerrainChunk.Size));
	}

	public Vector2I ChunkOrigin(Vector2I index) => Origin + index * TerrainChunk.Size;

	public bool Contains(Vector2I cell) => _chunks.ContainsKey(ChunkAt(cell));

	public IEnumerable<Vector2I> Cells()
	{
		foreach (var index in _chunks.Keys)
		{
			var origin = ChunkOrigin(index);
			for (var z = 0; z < TerrainChunk.Size; z++)
			for (var x = 0; x < TerrainChunk.Size; x++)
				yield return origin + new Vector2I(x, z);
		}
	}

	public TerrainCell GetCell(Vector2I cell)
	{
		var index = ChunkAt(cell);
		return _chunks.TryGetValue(index, out var chunk) && chunk is { IsValid: true }
			? chunk.GetCell(cell - ChunkOrigin(index)) : default;
	}

	public TerrainMaterial GetLayer(Vector2I cell, TerrainCell surface, int height)
	{
		if (height < 0 || height > surface.Height)
			return TerrainMaterial.Empty;
		if (height == surface.Height)
			return surface.Material;

		var index = ChunkAt(cell);
		return _chunks[index].GetLayer(cell - ChunkOrigin(index), surface, height);
	}

	public int GetTextureOrientation(Vector2I cell)
	{
		var index = ChunkAt(cell);
		return _chunks[index].GetTextureOrientation(cell - ChunkOrigin(index));
	}

#if TOOLS
	public void AddChunk(Vector2I index, TerrainChunk chunk)
	{
		if (_chunks.TryAdd(index, chunk))
			EmitChanged();
	}

	public void RemoveChunk(Vector2I index)
	{
		if (_chunks.Remove(index))
			EmitChanged();
	}

	public string GetStack(Vector2I cell)
	{
		var surface = GetCell(cell);
		if (surface.Material == TerrainMaterial.Empty)
			return string.Empty;

		Span<char> stack = stackalloc char[surface.Height + 1];
		for (var y = 0; y <= surface.Height; y++)
			stack[y] = TerrainChunk.MaterialCodes[(int)GetLayer(cell, surface, y)];
		return new string(stack);
	}

	public static string WithSurface(string stack, TerrainCell surface)
	{
		if (surface.Material == TerrainMaterial.Empty)
			return string.Empty;
		if (surface.Height is < 0 or > MaxHeight || surface.Height > stack.Length)
			throw new ArgumentOutOfRangeException(nameof(surface));

		return stack[..surface.Height] + TerrainChunk.MaterialCodes[(int)surface.Material];
	}

	public void ApplyStroke(TerrainStacks from, TerrainStacks to)
	{
		var changed = false;
		foreach (var (cell, stack) in to)
		{
			var index = ChunkAt(cell);
			if (!_chunks.TryGetValue(index, out var chunk) || GetStack(cell) != from[cell])
				continue;

			chunk.SetStack(cell - ChunkOrigin(index), stack);
			changed = true;
		}
		if (changed)
			EmitChanged();
	}
#endif
}
