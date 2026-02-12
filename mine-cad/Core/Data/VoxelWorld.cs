using System;
using System.Collections.Generic;
using System.Linq;

namespace MineCad.Core.Data;

/// <summary>
/// Sparse 3D voxel grid — the single source of truth for all block data.
/// Pure C# with no Godot dependencies.
/// </summary>
public class VoxelWorld
{
    private readonly Dictionary<Vector3I, BlockData> _blocks = new();

    /// <summary>Fired when a single block is placed or removed. Value is null on removal.</summary>
    public event Action<Vector3I, BlockData?>? BlockChanged;

    /// <summary>Fired when the world is completely cleared.</summary>
    public event Action? WorldCleared;

    /// <summary>Fired after a batch of blocks change (e.g. fill, paste).</summary>
    public event Action<IReadOnlyList<Vector3I>>? RegionChanged;

    /// <summary>World bounds — blocks outside this range are rejected.</summary>
    public WorldBounds Bounds { get; }

    public int BlockCount => _blocks.Count;

    public VoxelWorld(WorldBounds? bounds = null)
    {
        Bounds = bounds ?? WorldBounds.Default;
    }

    public BlockData? GetBlock(Vector3I position)
    {
        return _blocks.TryGetValue(position, out var block) ? block : null;
    }

    public void SetBlock(Vector3I position, BlockData block)
    {
        if (!Bounds.Contains(position))
            return;

        _blocks[position] = block;
        BlockChanged?.Invoke(position, block);
    }

    public void RemoveBlock(Vector3I position)
    {
        if (_blocks.Remove(position))
        {
            BlockChanged?.Invoke(position, null);
        }
    }

    /// <summary>
    /// Sets multiple blocks without firing individual events.
    /// Fires RegionChanged once at the end.
    /// </summary>
    public void SetBlocks(IReadOnlyList<(Vector3I Pos, BlockData Block)> blocks)
    {
        var changed = new List<Vector3I>();
        foreach (var (pos, block) in blocks)
        {
            if (!Bounds.Contains(pos))
                continue;
            _blocks[pos] = block;
            changed.Add(pos);
        }

        if (changed.Count > 0)
            RegionChanged?.Invoke(changed);
    }

    /// <summary>
    /// Removes multiple blocks without firing individual events.
    /// Fires RegionChanged once at the end.
    /// </summary>
    public void RemoveBlocks(IReadOnlyList<Vector3I> positions)
    {
        var changed = new List<Vector3I>();
        foreach (var pos in positions)
        {
            if (_blocks.Remove(pos))
                changed.Add(pos);
        }

        if (changed.Count > 0)
            RegionChanged?.Invoke(changed);
    }

    public IEnumerable<(Vector3I Pos, BlockData Block)> GetBlocksAtLevel(int y)
    {
        return _blocks
            .Where(kvp => kvp.Key.Y == y)
            .Select(kvp => (kvp.Key, kvp.Value));
    }

    public IEnumerable<(Vector3I Pos, BlockData Block)> GetAllBlocks()
    {
        return _blocks.Select(kvp => (kvp.Key, kvp.Value));
    }

    /// <summary>
    /// Returns the axis-aligned bounding box of all placed blocks,
    /// or null if the world is empty.
    /// </summary>
    public (Vector3I Min, Vector3I Max)? GetBounds()
    {
        if (_blocks.Count == 0)
            return null;

        var min = new Vector3I(int.MaxValue, int.MaxValue, int.MaxValue);
        var max = new Vector3I(int.MinValue, int.MinValue, int.MinValue);

        foreach (var pos in _blocks.Keys)
        {
            min = new Vector3I(
                Math.Min(min.X, pos.X),
                Math.Min(min.Y, pos.Y),
                Math.Min(min.Z, pos.Z));
            max = new Vector3I(
                Math.Max(max.X, pos.X),
                Math.Max(max.Y, pos.Y),
                Math.Max(max.Z, pos.Z));
        }

        return (min, max);
    }

    public bool HasBlock(Vector3I position) => _blocks.ContainsKey(position);

    public void Clear()
    {
        _blocks.Clear();
        WorldCleared?.Invoke();
    }
}
