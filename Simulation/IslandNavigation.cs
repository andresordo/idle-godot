using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Idle.Simulation.Content;
using Cell = (int X, int Z);

namespace Idle.Simulation;

public sealed class IslandNavigation
{
    public readonly record struct Surface(int Height, float SurfaceHeight, bool IsWater);

    private static readonly Cell[] Sides = [(-1, 0), (1, 0), (0, -1), (0, 1)];

    private readonly HashSet<Cell> _trees = [];
    private readonly HashSet<Cell> _blocked = [];
    private readonly Func<Cell, Surface?> _getSurface;
    private readonly List<Cell> _shore;

    public IslandNavigation(IEnumerable<Cell> cells, Func<Cell, Surface?> getSurface)
    {
        _getSurface = getSurface;
        _shore = cells.Where(IsShore).ToList();
    }

    public void AddTree(Cell cell) => _trees.Add(cell);

    public void Block(Cell cell) => _blocked.Add(cell);

    public bool IsOccupied(Cell cell) => _trees.Contains(cell) || _blocked.Contains(cell);

    public (Vector3 Position, SkillActionId? Action)? FindDestination(Vector2 start, Cell target, int maxHeight)
    {
        if (_trees.Contains(target))
            return FindSkillDestination(start, target, Neighbors(target), SkillActions.ChopNormalTree.Id, maxHeight);
        if (IsWater(target))
            return FindSkillDestination(start, target, _shore, SkillActions.FishPond.Id, maxHeight);

        if (GetReachableHeight(start, new Vector2(target.X, target.Z), maxHeight) is not { } height)
            return null;

        return (new Vector3(target.X, height, target.Z), null);
    }

    private (Vector3 Position, SkillActionId? Action)? FindSkillDestination(
        Vector2 start, Cell target, IEnumerable<Cell> candidates, SkillActionId action, int maxHeight)
    {
        Vector3? closest = null;
        var bestDistance = (int.MaxValue, float.PositiveInfinity);
        foreach (var cell in candidates)
        {
            var dx = target.X - cell.X;
            var dz = target.Z - cell.Z;
            var end = new Vector2(cell.X, cell.Z);
            var distance = (dx * dx + dz * dz, Vector2.DistanceSquared(start, end));
            if (distance.CompareTo(bestDistance) >= 0 || IsWater(cell) ||
                GetReachableHeight(start, end, maxHeight) is not { } height)
                continue;

            closest = new Vector3(cell.X, height, cell.Z);
            bestDistance = distance;
        }
        return closest is { } position ? (position, action) : null;
    }

    public float? GetReachableHeight(Vector2 start, Vector2 end, int maxHeight)
    {
        var cell = RoundToCell(start);
        var target = RoundToCell(end);
        var height = GetWalkableHeight(target, maxHeight);
        if (height is null)
            return null;

        var stepX = Math.Sign(target.X - cell.X);
        var stepZ = Math.Sign(target.Z - cell.Z);
        var distance = Vector2.Abs(end - start);
        while (cell != target)
        {
            var nextX = cell.X == target.X ? float.PositiveInfinity
                : MathF.Abs(cell.X + stepX * 0.5f - start.X) / distance.X;
            var nextZ = cell.Z == target.Z ? float.PositiveInfinity
                : MathF.Abs(cell.Z + stepZ * 0.5f - start.Y) / distance.Y;
            if (nextX <= nextZ)
                cell.X += stepX;
            if (nextZ <= nextX)
                cell.Z += stepZ;

            if (cell != target && GetWalkableHeight(cell, maxHeight) is null)
                return null;
        }

        return height;
    }

    private float? GetWalkableHeight(Cell cell, int maxHeight)
    {
        if (_getSurface(cell) is not { } terrain || terrain.Height > maxHeight || IsOccupied(cell))
            return null;

        return terrain.SurfaceHeight;
    }

    private bool IsWater(Cell cell) => _getSurface(cell) is { IsWater: true };

    private bool IsShore(Cell cell)
    {
        if (_getSurface(cell) is not { IsWater: false })
            return false;

        foreach (var side in Sides)
            if (IsWater((cell.X + side.X, cell.Z + side.Z)))
                return true;
        return false;
    }

    private static Cell RoundToCell(Vector2 position) => ((int)MathF.Round(position.X), (int)MathF.Round(position.Y));

    private static IEnumerable<Cell> Neighbors(Cell cell)
    {
        foreach (var side in Sides)
            yield return (cell.X + side.X, cell.Z + side.Z);
    }
}
